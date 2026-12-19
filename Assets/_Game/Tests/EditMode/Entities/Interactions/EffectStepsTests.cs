using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Entities.Interactions;
using Assets._Game.Scripts.Entities.Interactions.Steps;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Entities.Units;
using Assets._Game.Scripts.Infrastructure.Calculators;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using NUnit.Framework;
using System.Collections.Generic;
using static Assets._Game.Scripts.Entities.Interactions.InteractionDefinition.SetAnimatorValueStepData;

namespace Assets._Game.Tests.EditMode.Entities.Interactions
{
    public sealed class EffectStepsTests
    {
        private const float Tolerance = 0.0001f;

        private GlobalEventBus _bus;
        private Entity _source;
        private Entity _target;
        private HealthModule _targetHealth;
        private List<DamageAppliedEvent> _damageEvents;
        private List<HealAppliedEvent> _healEvents;

        [SetUp]
        public void SetUp()
        {
            _bus = new GlobalEventBus();
            _source = new Entity(null);
            _target = CreateEntityWithHealth(100f, out _targetHealth);
            _damageEvents = new List<DamageAppliedEvent>();
            _healEvents = new List<HealAppliedEvent>();
            _bus.Subscribe<DamageAppliedEvent>(_damageEvents.Add);
            _bus.Subscribe<HealAppliedEvent>(_healEvents.Add);
        }

        [Test]
        public void DealDamageTick_TargetWithHealth_AppliesDamageAndPublishesAppliedAmount()
        {
            var step = new DealDamageStep(new DamageSpec { Source = DamageSourceType.Action }, new FixedDamageCalculator(30, true), _bus);
            var context = new InteractionContext(_source, _target, null);
            step.Start(context);

            var status = step.Tick(context, 0f);

            Assert.AreEqual(StepStatus.Completed, status);
            Assert.AreEqual(70f, _targetHealth.CurrentHealth, Tolerance);
            Assert.AreEqual(1, _damageEvents.Count);
            Assert.AreEqual(30f, _damageEvents[0].Damage, Tolerance);
            Assert.IsTrue(_damageEvents[0].IsCritical);
            Assert.AreEqual(DamageSourceType.Action, _damageEvents[0].SourceType);
        }

        [Test]
        public void DealDamageTick_OverkillDamage_PublishesOnlyRemainingHealth()
        {
            var step = new DealDamageStep(default, new FixedDamageCalculator(500, false), _bus);
            var context = new InteractionContext(_source, _target, null);
            step.Start(context);

            step.Tick(context, 0f);

            Assert.AreEqual(0f, _targetHealth.CurrentHealth, Tolerance);
            Assert.AreEqual(100f, _damageEvents[0].Damage, Tolerance);
        }

        [Test]
        public void DealDamageTick_TickedAgain_DealsDamageOnce()
        {
            var step = new DealDamageStep(default, new FixedDamageCalculator(10, false), _bus);
            var context = new InteractionContext(_source, _target, null);
            step.Start(context);

            step.Tick(context, 0f);
            step.Tick(context, 0f);

            Assert.AreEqual(90f, _targetHealth.CurrentHealth, Tolerance);
            Assert.AreEqual(1, _damageEvents.Count);
        }

        [Test]
        public void DealDamageTick_TargetWithoutHealth_CompletesWithoutEvent()
        {
            var step = new DealDamageStep(default, new FixedDamageCalculator(10, false), _bus);
            var context = new InteractionContext(_source, new Entity(null), null);
            step.Start(context);

            var status = step.Tick(context, 0f);

            Assert.AreEqual(StepStatus.Completed, status);
            Assert.AreEqual(0, _damageEvents.Count);
        }

        [Test]
        public void HealTick_DamagedTarget_HealsAndPublishes()
        {
            _targetHealth.ApplyDamage(50f);
            var step = new HealStep(20, _bus);
            var context = new InteractionContext(_source, _target, null);
            step.Start(context);

            step.Tick(context, 0f);

            Assert.AreEqual(70f, _targetHealth.CurrentHealth, Tolerance);
            Assert.AreEqual(20f, _healEvents[0].Heal, Tolerance);
        }

        [Test]
        public void HealTick_NearlyFullTarget_PublishesOnlyHealedAmount()
        {
            _targetHealth.ApplyDamage(5f);
            var step = new HealStep(20, _bus);
            var context = new InteractionContext(_source, _target, null);
            step.Start(context);

            step.Tick(context, 0f);

            Assert.AreEqual(100f, _targetHealth.CurrentHealth, Tolerance);
            Assert.AreEqual(1, _healEvents.Count);
            Assert.AreEqual(5f, _healEvents[0].Heal, Tolerance);
        }

        [Test]
        public void HealTick_FullTarget_PublishesNothing()
        {
            var step = new HealStep(20, _bus);
            var context = new InteractionContext(_source, _target, null);
            step.Start(context);

            step.Tick(context, 0f);

            CollectionAssert.IsEmpty(_healEvents);
        }

        [Test]
        public void ReviveTick_PublishesInPlaceReviveForTarget()
        {
            var requests = new List<EntityReviveRequest>();
            _bus.Subscribe<EntityReviveRequest>(requests.Add);
            var step = new ReviveStep(_bus);
            var context = new InteractionContext(_source, _target, null);
            step.Start(context);

            step.Tick(context, 0f);
            step.Tick(context, 0f);

            Assert.AreEqual(1, requests.Count);
            Assert.AreSame(_target, requests[0].Entity);
            Assert.IsTrue(requests[0].InPlace);
        }

        [Test]
        public void SetAnimatorValueTick_EntityWithoutAppearance_Fails()
        {
            var step = new SetAnimatorValueStep(default(EntityAnimatorParameterName), 1, ApplyToTarget.Source);
            var context = new InteractionContext(_source, _target, null);

            var status = step.Tick(context, 0f);

            Assert.AreEqual(StepStatus.Failed, status);
        }

        [Test]
        public void OverrideControlTick_TargetWithoutControl_Fails()
        {
            var step = new OverrideControlStep(null);
            var context = new InteractionContext(_source, _target, null);
            step.Start(context);

            var status = step.Tick(context, 0f);

            Assert.AreEqual(StepStatus.Failed, status);
        }

        [Test]
        public void OverrideControlTick_TargetWithControl_RequestsProviderOnTarget()
        {
            var provider = new PlayerControlProvider();
            var step = new OverrideControlStep(provider);
            _target.AddModule(new ControlModule());
            var requests = new List<ControlProviderAddRequest>();
            _target.Subscribe<ControlProviderAddRequest>(requests.Add);
            var context = new InteractionContext(_source, _target, null);
            step.Start(context);

            var status = step.Tick(context, 0f);

            Assert.AreEqual(StepStatus.Completed, status);
            Assert.AreEqual(1, requests.Count);
            Assert.AreSame(provider, requests[0].Provider);
        }

        private static Entity CreateEntityWithHealth(float maxHealth, out HealthModule health)
        {
            health = new HealthModule();
            var entity = new Entity(null);
            entity.AddModule(new StatModule(new StatsController(new[] { (StatId.HpMax, maxHealth) }, new StatRegulator())));
            entity.AddModule(health);
            health.Initialize();
            return entity;
        }

        private sealed class FixedDamageCalculator : IDamageCalculator
        {
            private readonly int _damage;
            private readonly bool _isCritical;

            public FixedDamageCalculator(int damage, bool isCritical)
            {
                _damage = damage;
                _isCritical = isCritical;
            }

            public int Calculate(in DamageSpec spec, Entity source, Entity target, out bool isCritical)
            {
                isCritical = _isCritical;
                return _damage;
            }
        }
    }
}
