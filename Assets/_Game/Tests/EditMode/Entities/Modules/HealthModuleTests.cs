using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Infrastructure.Persistence;
using NUnit.Framework;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Entities.Modules
{
    public sealed class HealthModuleTests
    {
        private const float Tolerance = 0.0001f;

        private readonly StatModifierSource _source = StatModifierSource.FromStatusEffect("debuff");

        private Entity _entity;
        private StatModule _stats;
        private HealthModule _health;
        private List<(float Previous, float Current)> _changes;

        [SetUp]
        public void SetUp()
        {
            _stats = new StatModule(new StatsController(new[] { (StatId.HpMax, 100f) }, new StatRegulator()));
            _health = new HealthModule();
            _entity = new Entity(null);
            _entity.AddModule(_stats);
            _entity.AddModule(_health);
            _entity.AddModule(new RestrictionStateModule());
            _health.Initialize();
            _changes = new List<(float, float)>();
            _health.Changed += (previous, current) => _changes.Add((previous, current));
        }

        [Test]
        public void Initialize_WithStatModule_SetsCurrentHealthToMax()
        {
            Assert.AreEqual(100f, _health.MaxHealth, Tolerance);
            Assert.AreEqual(100f, _health.CurrentHealth, Tolerance);
            Assert.AreEqual(1f, _health.HealthRatio, Tolerance);
        }

        [Test]
        public void Initialize_WithoutStatModule_LogsError()
        {
            var entity = new Entity(null);
            var health = new HealthModule();
            entity.AddModule(health);
            LogAssert.Expect(LogType.Error, new Regex("requires it"));

            health.Initialize();

            Assert.AreEqual(0f, health.CurrentHealth);
            Assert.AreEqual(0f, health.HealthRatio);
        }

        [Test]
        public void ApplyDamage_LessThanCurrent_ReturnsDealtDamageAndRaisesChanged()
        {
            var dealt = _health.ApplyDamage(30f);

            Assert.AreEqual(30f, dealt, Tolerance);
            Assert.AreEqual(70f, _health.CurrentHealth, Tolerance);
            Assert.AreEqual(1, _changes.Count);
            Assert.AreEqual(100f, _changes[0].Previous, Tolerance);
            Assert.AreEqual(70f, _changes[0].Current, Tolerance);
        }

        [Test]
        public void ApplyDamage_MoreThanCurrent_StopsAtZeroAndReturnsRemainingHealth()
        {
            _health.ApplyDamage(80f);

            var dealt = _health.ApplyDamage(50f);

            Assert.AreEqual(20f, dealt, Tolerance);
            Assert.AreEqual(0f, _health.CurrentHealth, Tolerance);
        }

        [TestCase(0f)]
        [TestCase(-10f)]
        public void ApplyDamage_NonPositive_DoesNothing(float damage)
        {
            var dealt = _health.ApplyDamage(damage);

            Assert.AreEqual(0f, dealt);
            Assert.AreEqual(100f, _health.CurrentHealth, Tolerance);
            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void Heal_AboveMax_StopsAtMaxAndReturnsHealedAmount()
        {
            _health.ApplyDamage(30f);

            var healed = _health.Heal(50f);

            Assert.AreEqual(30f, healed, Tolerance);
            Assert.AreEqual(100f, _health.CurrentHealth, Tolerance);
        }

        [TestCase(0f)]
        [TestCase(-10f)]
        public void Heal_NonPositive_DoesNothing(float value)
        {
            _health.ApplyDamage(30f);

            var healed = _health.Heal(value);

            Assert.AreEqual(0f, healed);
            Assert.AreEqual(70f, _health.CurrentHealth, Tolerance);
        }

        [Test]
        public void Heal_AtFullHealth_ReturnsZeroWithoutChange()
        {
            var healed = _health.Heal(10f);

            Assert.AreEqual(0f, healed);
            Assert.AreEqual(0, _changes.Count);
        }

        [Test]
        public void SetCurrentHealth_OutOfRange_IsClamped()
        {
            _health.SetCurrentHealth(500f);
            var aboveMax = _health.CurrentHealth;
            _health.SetCurrentHealth(-5f);

            Assert.AreEqual(100f, aboveMax, Tolerance);
            Assert.AreEqual(0f, _health.CurrentHealth, Tolerance);
        }

        [Test]
        public void SetBaseHpMax_BelowCurrent_ClampsCurrentHealth()
        {
            _stats.SetBase(StatId.HpMax, 40f);

            Assert.AreEqual(40f, _health.MaxHealth, Tolerance);
            Assert.AreEqual(40f, _health.CurrentHealth, Tolerance);
        }

        [Test]
        public void SetBaseHpMax_AboveCurrent_KeepsCurrentHealth()
        {
            _health.ApplyDamage(50f);

            _stats.SetBase(StatId.HpMax, 200f);

            Assert.AreEqual(200f, _health.MaxHealth, Tolerance);
            Assert.AreEqual(50f, _health.CurrentHealth, Tolerance);
            Assert.AreEqual(0.25f, _health.HealthRatio, Tolerance);
        }

        [Test]
        [Ignore("Known bug: a modifier that makes HpMax negative makes the health setter call Math.Clamp with min > max, which throws (follows from the base-only NonNegative restriction)")]
        public void AddModifiers_HpMaxBelowZero_DoesNotThrowAndHealthIsZero()
        {
            Assert.DoesNotThrow(() => _stats.AddModifiers(_source, new[] { new StatModifier(StatId.HpMax, StatStage.Add, StatOperation.Add, -150f) }));

            Assert.AreEqual(0f, _health.CurrentHealth, Tolerance);
        }

        [Test]
        public void SaveAndApply_CreatedEntity_RestoresHealthAndDeath()
        {
            var factory = new HealthModuleFactory();
            _entity.MarkCreated();
            _health.ApplyDamage(100f);
            _entity.GetModule<RestrictionStateModule>().Add(RestrictionState.Dead);
            var save = new EntitySave();
            factory.Save(_entity, save);
            var target = CreateCreatedEntity(out var targetHealth, out var targetRestrictions);

            factory.Apply(target, save);

            Assert.AreEqual(0f, targetHealth.CurrentHealth, Tolerance);
            Assert.IsTrue(targetRestrictions.Has(RestrictionState.Dead));
        }

        [Test]
        public void SaveAndApply_AliveEntity_RestoresHealthWithoutDeath()
        {
            var factory = new HealthModuleFactory();
            _health.ApplyDamage(35f);
            var save = new EntitySave();
            factory.Save(_entity, save);
            var target = CreateCreatedEntity(out var targetHealth, out var targetRestrictions);

            factory.Apply(target, save);

            Assert.AreEqual(65f, targetHealth.CurrentHealth, Tolerance);
            Assert.IsFalse(targetRestrictions.Has(RestrictionState.Dead));
        }

        [Test]
        public void Apply_EntityNotCreated_WaitsForViewBound()
        {
            var factory = new HealthModuleFactory();
            var save = new EntitySave { HealthSave = new HealthSave { CurrentHealth = 40f, IsDead = false } };

            factory.Apply(_entity, save);
            var beforeViewBound = _health.CurrentHealth;
            _entity.Publish(new EntityViewBoundEvent());

            Assert.AreEqual(100f, beforeViewBound, Tolerance);
            Assert.AreEqual(40f, _health.CurrentHealth, Tolerance);
        }

        private static Entity CreateCreatedEntity(out HealthModule health, out RestrictionStateModule restrictions)
        {
            health = new HealthModule();
            restrictions = new RestrictionStateModule();
            var entity = new Entity(null);
            entity.AddModule(new StatModule(new StatsController(new[] { (StatId.HpMax, 100f) }, new StatRegulator())));
            entity.AddModule(health);
            entity.AddModule(restrictions);
            health.Initialize();
            entity.MarkCreated();
            return entity;
        }
    }
}
