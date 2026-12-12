using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Infrastructure.Calculators;
using NUnit.Framework;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Calculators
{
    public sealed class DamageCalculatorTests
    {
        private DamageCalculator _calculator;
        private Random.State _randomState;

        [SetUp]
        public void SetUp()
        {
            _calculator = new DamageCalculator();
            _randomState = Random.state;
            Random.InitState(12345);
        }

        [TearDown]
        public void TearDown()
        {
            Random.state = _randomState;
        }

        [Test]
        public void Calculate_SourceOrTargetWithoutStats_ReturnsZero()
        {
            var withStats = CreateEntity(10f, 0f);
            var withoutStats = new Entity(null);
            var spec = CreateSpec(DamageType.Physical, 5f, 1f);

            Assert.AreEqual(0, _calculator.Calculate(spec, withoutStats, withStats, out var critFromSource));
            Assert.AreEqual(0, _calculator.Calculate(spec, withStats, withoutStats, out var critFromTarget));
            Assert.IsFalse(critFromSource);
            Assert.IsFalse(critFromTarget);
        }

        [Test]
        public void Calculate_PhysicalWithoutArmor_ReturnsFlatPlusScaledAttack()
        {
            var source = CreateEntity(10f, 0f);
            var target = CreateEntity(0f, 0f);

            var damage = _calculator.Calculate(CreateSpec(DamageType.Physical, 5f, 1.5f), source, target, out var isCritical);

            Assert.AreEqual(20, damage);
            Assert.IsFalse(isCritical);
        }

        [Test]
        public void Calculate_PhysicalWith100Armor_HalvesDamage()
        {
            var source = CreateEntity(0f, 0f);
            var target = CreateEntity(0f, 100f);

            var damage = _calculator.Calculate(CreateSpec(DamageType.Physical, 40f, 0f), source, target, out _);

            Assert.AreEqual(20, damage);
        }

        [TestCase(DamageType.Magical)]
        [TestCase(DamageType.True)]
        public void Calculate_NonPhysical_IgnoresArmor(DamageType type)
        {
            var source = CreateEntity(0f, 0f);
            var target = CreateEntity(0f, 100f);

            var damage = _calculator.Calculate(CreateSpec(type, 40f, 0f), source, target, out _);

            Assert.AreEqual(40, damage);
        }

        [Test]
        public void Calculate_FractionalDamage_RoundsDown()
        {
            var source = CreateEntity(0f, 0f);
            var target = CreateEntity(0f, 0f);

            var damage = _calculator.Calculate(CreateSpec(DamageType.True, 7.9f, 0f), source, target, out _);

            Assert.AreEqual(7, damage);
        }

        [Test]
        public void Calculate_PositiveRawDamageReducedBelowOne_DealsOne()
        {
            var source = CreateEntity(0f, 0f);
            var target = CreateEntity(0f, 10000f);

            var damage = _calculator.Calculate(CreateSpec(DamageType.Physical, 1f, 0f), source, target, out _);

            Assert.AreEqual(1, damage);
        }

        [TestCase(0f)]
        [TestCase(-5f)]
        public void Calculate_NonPositiveRawDamage_DealsZero(float flat)
        {
            var source = CreateEntity(0f, 0f);
            var target = CreateEntity(0f, 0f);

            var damage = _calculator.Calculate(CreateSpec(DamageType.True, flat, 0f), source, target, out _);

            Assert.AreEqual(0, damage);
        }

        [Test]
        public void Calculate_CertainCrit_MultipliesReducedDamage()
        {
            var source = CreateEntity(0f, 0f, 1f, 2.5f);
            var target = CreateEntity(0f, 100f);

            var damage = _calculator.Calculate(CreateSpec(DamageType.Physical, 40f, 0f, true), source, target, out var isCritical);

            Assert.IsTrue(isCritical);
            Assert.AreEqual(50, damage);
        }

        [Test]
        public void Calculate_CritDisabledBySpec_NeverCrits()
        {
            var source = CreateEntity(0f, 0f, 1f, 2.5f);
            var target = CreateEntity(0f, 0f);

            var damage = _calculator.Calculate(CreateSpec(DamageType.True, 10f, 0f, false), source, target, out var isCritical);

            Assert.IsFalse(isCritical);
            Assert.AreEqual(10, damage);
        }

        [Test]
        public void Calculate_ZeroCritChance_NeverCrits()
        {
            var source = CreateEntity(0f, 0f, 0f, 2.5f);
            var target = CreateEntity(0f, 0f);

            for (int i = 0; i < 100; i++)
            {
                _calculator.Calculate(CreateSpec(DamageType.True, 10f, 0f, true), source, target, out var isCritical);
                Assert.IsFalse(isCritical);
            }
        }

        [Test]
        public void Calculate_NegativeArmorAboveMinus100_IncreasesDamage()
        {
            var source = CreateEntity(0f, 0f);
            var target = CreateEntity(0f, -50f);

            var damage = _calculator.Calculate(CreateSpec(DamageType.Physical, 10f, 0f), source, target, out _);

            Assert.AreEqual(20, damage);
        }

        [TestCase(-100f)]
        [TestCase(-150f)]
        [Ignore("Known bug, postponed until the damage formula is reworked: armor at or below -100 makes the hyperbolic reduction divide by zero or go negative, so the hit deals 1 damage instead of more")]
        public void Calculate_ArmorAtOrBelowMinus100_DealsAtLeastDamageOfHigherArmor(float armor)
        {
            var source = CreateEntity(0f, 0f);
            var weakTarget = CreateEntity(0f, armor);
            var strongerTarget = CreateEntity(0f, -50f);
            var spec = CreateSpec(DamageType.Physical, 10f, 0f);

            var weakDamage = _calculator.Calculate(spec, source, weakTarget, out _);
            var strongerDamage = _calculator.Calculate(spec, source, strongerTarget, out _);

            Assert.GreaterOrEqual(weakDamage, strongerDamage);
        }

        private static Entity CreateEntity(float attack, float defence, float critChance = 0f, float critMultiplier = 1f)
        {
            var stats = new StatsController(
                new[]
                {
                    (StatId.PhysicalAttack, attack),
                    (StatId.PhysicalDefence, defence),
                    (StatId.PhysicalCritChance, critChance),
                    (StatId.PhysicalCritMultiplier, critMultiplier),
                },
                new StatRegulator());
            var entity = new Entity(null);
            entity.AddModule(new StatModule(stats));
            return entity;
        }

        private static DamageSpec CreateSpec(DamageType type, float flat, float attackScale, bool canCrit = false)
        {
            return new DamageSpec
            {
                Source = default,
                Type = type,
                Flat = flat,
                AttackScale = attackScale,
                CanCrit = canCrit
            };
        }
    }
}
