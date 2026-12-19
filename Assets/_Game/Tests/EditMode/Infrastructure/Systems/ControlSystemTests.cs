using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using NUnit.Framework;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class ControlSystemTests
    {
        private ControlSystem _system;
        private ControlModule _control;
        private RestrictionStateModule _restrictions;

        [SetUp]
        public void SetUp()
        {
            var entities = new EntityRepository();
            _system = new ControlSystem(new GlobalEventBus(), entities, null);

            var entity = new Entity(null);
            _control = new ControlModule();
            entity.AddModule(_control);
            _restrictions = new RestrictionStateModule();
            entity.AddModule(_restrictions);
            entities.Add(entity);
            entity.MarkCreated();
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
        }

        [Test]
        public void Tick_TwoAdjacentExpiredProviders_RemovesBoth()
        {
            _control.AddProvider(new StubProvider(false));
            _control.AddProvider(new StubProvider(false));

            _system.Tick(0.1f);

            CollectionAssert.IsEmpty(_control.Providers);
        }

        [Test]
        public void Tick_ExpiredAndActiveProviders_KeepsOnlyActive()
        {
            var active = new StubProvider(true);
            _control.AddProvider(new StubProvider(false));
            _control.AddProvider(active);
            _control.AddProvider(new StubProvider(false));

            _system.Tick(0.1f);

            CollectionAssert.AreEqual(new[] { active }, _control.Providers);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AiToggleRequest_OtherProviders_AreNotReset(bool enabled)
        {
            var stun = new StubProvider(true);
            _control.AddProvider(stun);

            _control.Entity.Publish(new EntityAiToggleRequest(enabled));

            Assert.AreEqual(0, stun.ResetCount);
            CollectionAssert.Contains(_control.Providers, stun);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void AiToggleRequest_ActiveStun_StaysStunned(bool enabled)
        {
            var stun = new StunControlProvider(5f);
            _control.SetProvider("stun", stun);

            _control.Entity.Publish(new EntityAiToggleRequest(enabled));
            _system.Tick(0.1f);

            Assert.IsTrue(_restrictions.Has(RestrictionState.Stunned));
            CollectionAssert.Contains(_control.Providers, stun);
        }

        [Test]
        public void Repositioned_ActiveStun_StaysStunned()
        {
            var stun = new StunControlProvider(5f);
            _control.SetProvider("stun", stun);

            _control.Entity.Publish(new EntityRepositionedEvent(Vector2.zero));
            _system.Tick(0.1f);

            Assert.IsTrue(_restrictions.Has(RestrictionState.Stunned));
            CollectionAssert.Contains(_control.Providers, stun);
        }

        [Test]
        public void Repositioned_BaseProvider_IsReset()
        {
            var ai = new StubProvider(true);
            _control.AddProvider(ai);

            _control.Entity.Publish(new EntityRepositionedEvent(Vector2.zero));

            Assert.AreEqual(1, ai.ResetCount);
        }

        [Test]
        public void Repositioned_WanderingEntity_MovesWanderAnchor()
        {
            var wander = new WanderBehaviourModule(1f, 2f, 3f) { AnchorPoint = new Vector2(1f, 1f), CurrentPoint = new Vector2(2f, 2f) };
            _control.Entity.AddModule(wander);

            _control.Entity.Publish(new EntityRepositionedEvent(new Vector2(1005f, 6f)));

            Assert.AreEqual(new Vector2(1005f, 6f), wander.AnchorPoint);
            Assert.IsNull(wander.CurrentPoint);
        }

        [Test]
        public void ControlProviderAddRequest_DeadEntity_AddsProvider()
        {
            var provider = new StubProvider(true);
            _restrictions.Add(RestrictionState.Dead);

            _control.Entity.Publish(new ControlProviderAddRequest(provider));

            CollectionAssert.AreEqual(new[] { provider }, _control.Providers);
        }

        [Test]
        public void ControlProviderRemoveRequest_AddedProvider_RemovesAndResetsIt()
        {
            var provider = new StubProvider(true);
            _control.AddProvider(provider);

            _control.Entity.Publish(new ControlProviderRemoveRequest(provider));

            CollectionAssert.IsEmpty(_control.Providers);
            Assert.AreEqual(1, provider.ResetCount);
        }

        [Test]
        public void Tick_StunExpires_RemovesStunned()
        {
            _control.SetProvider("stun", new StunControlProvider(0.5f));

            _system.Tick(1f);
            _system.Tick(0.1f);

            Assert.IsFalse(_restrictions.Has(RestrictionState.Stunned));
            CollectionAssert.IsEmpty(_control.Providers);
        }

        private sealed class StubProvider : IControlProvider
        {
            public int ResetCount { get; private set; }

            public ControlPriority Priority => ControlPriority.BaseAI;
            public ControlMask Mask => ControlMask.All;
            public bool IsAlive { get; }

            public StubProvider(bool isPersisted)
            {
                IsAlive = isPersisted;
            }

            public void Initialize(Entity entity)
            {
            }

            public void Tick(float delta)
            {
            }

            public void Reset()
            {
                ResetCount++;
            }
        }
    }
}
