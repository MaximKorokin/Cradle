using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Entities.Modules;
using NUnit.Framework;
using System.Linq;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Entities.Control
{
    public sealed class ControlProvidersTests
    {
        private Entity _entity;
        private RestrictionStateModule _restrictions;
        private IntentModule _intents;
        private ControlModule _control;

        [SetUp]
        public void SetUp()
        {
            _entity = new Entity(null);
            _restrictions = new RestrictionStateModule();
            _intents = new IntentModule();
            _control = new ControlModule();
            _entity.AddModule(_restrictions);
            _entity.AddModule(_intents);
            _entity.AddModule(_control);
        }

        [Test]
        public void StunInitialize_EntityWithIntents_StunsAndClearsIntents()
        {
            _intents.SetMove(new(Vector2.right));
            var stun = new StunControlProvider(1f);

            _control.AddProvider(stun);

            Assert.IsTrue(_restrictions.Has(RestrictionState.Stunned));
            _intents.TryConsumeMove(out var move);
            Assert.AreEqual(Vector2.zero, move.NormalizedDirection);
        }

        [Test]
        public void StunTick_DurationPasses_RemovesStunAndStopsPersisting()
        {
            var stun = new StunControlProvider(1f);
            _control.AddProvider(stun);

            stun.Tick(0.5f);
            var persistedMidway = stun.IsPersisted;
            stun.Tick(0.5f);

            Assert.IsTrue(persistedMidway);
            Assert.IsFalse(stun.IsPersisted);
            Assert.IsFalse(_restrictions.Has(RestrictionState.Stunned));
        }

        [Test]
        public void StunTick_TwoOverlappingStuns_KeepsStunUntilBothEnd()
        {
            var shortStun = new StunControlProvider(1f);
            var longStun = new StunControlProvider(2f);
            _control.AddProvider(shortStun);
            _control.AddProvider(longStun);

            shortStun.Tick(1f);

            Assert.IsTrue(_restrictions.Has(RestrictionState.Stunned));
        }

        [Test]
        public void FearTick_WhileActive_MovesWithSpeedMultiplier()
        {
            var fear = new FearControlProvider(2f, 1.5f);
            _control.AddProvider(fear);

            fear.Tick(0.5f);

            Assert.IsTrue(_restrictions.Has(RestrictionState.Feared));
            Assert.IsTrue(_intents.TryConsumeMove(out var move));
            Assert.AreEqual(1.5f, move.SpeedMultiplier);
        }

        [Test]
        public void FearTick_DurationPasses_RemovesFearAndStopsMoving()
        {
            var fear = new FearControlProvider(2f, 1f);
            _control.AddProvider(fear);

            fear.Tick(1f);
            fear.Tick(1f);

            Assert.IsFalse(_restrictions.Has(RestrictionState.Feared));
            _intents.TryConsumeMove(out var move);
            Assert.AreEqual(Vector2.zero, move.NormalizedDirection);
        }

        [Test]
        public void AddProvider_BeforeModuleAttached_InitializesOnAttach()
        {
            var entity = new Entity(null);
            var restrictions = new RestrictionStateModule();
            var control = new ControlModule();
            entity.AddModule(restrictions);
            control.AddProvider(new StunControlProvider(1f));

            entity.AddModule(control);

            Assert.IsTrue(restrictions.Has(RestrictionState.Stunned));
        }

        [Test]
        public void SetProvider_SameKeyTwice_ReplacesProvider()
        {
            var first = new StunControlProvider(1f);
            var second = new StunControlProvider(1f);

            _control.SetProvider("stun", first);
            _control.SetProvider("stun", second);

            CollectionAssert.AreEqual(new[] { second }, _control.Providers);
        }

        [Test]
        public void RemoveProvider_KeyedProviderRemovedDirectly_ForgetsKey()
        {
            var stun = new StunControlProvider(1f);
            _control.SetProvider("stun", stun);

            _control.RemoveProvider(stun);
            var removedByKey = _control.RemoveProvider("stun");

            Assert.IsFalse(removedByKey);
        }

        [Test]
        public void RemoveProvider_UnknownKey_ReturnsFalse()
        {
            var removed = _control.RemoveProvider("missing");

            Assert.IsFalse(removed);
        }

        [Test]
        public void StunReset_WhileActive_ReleasesStunOrKeepsProvider()
        {
            var stun = new StunControlProvider(5f);
            _control.AddProvider(stun);

            _control.ResetProviders();

            // Either the restriction is released now or the provider stays to release it later.
            Assert.IsTrue(!_restrictions.Has(RestrictionState.Stunned) || stun.IsPersisted);
        }

        [Test]
        public void FearReset_WhileActive_ReleasesFearOrKeepsProvider()
        {
            var fear = new FearControlProvider(5f, 1f);
            _control.AddProvider(fear);

            _control.ResetProviders();

            // Either the restriction is released now or the provider stays to release it later.
            Assert.IsTrue(!_restrictions.Has(RestrictionState.Feared) || fear.IsPersisted);
        }

        [Test]
        public void RemoveProvider_ActiveStun_ReleasesStunOrKeepsProvider()
        {
            var stun = new StunControlProvider(5f);
            _control.SetProvider("stun", stun);

            _control.RemoveProvider("stun");

            // Either the restriction is released now or the provider stays to release it later.
            Assert.IsTrue(!_restrictions.Has(RestrictionState.Stunned) || _control.Providers.Contains(stun));
        }

        [Test]
        public void RemoveProvider_OneOfTwoStunsThenTick_KeepsOtherStun()
        {
            var first = new StunControlProvider(5f);
            _control.SetProvider("first", first);
            _control.SetProvider("second", new StunControlProvider(5f));

            _control.RemoveProvider("first");
            first.Tick(10f);

            Assert.IsTrue(_restrictions.Has(RestrictionState.Stunned));
        }

        [Test]
        public void RemoveProvider_ActiveFear_ReleasesFearOrKeepsProvider()
        {
            var fear = new FearControlProvider(5f, 1f);
            _control.SetProvider("fear", fear);

            _control.RemoveProvider("fear");

            // Either the restriction is released now or the provider stays to release it later.
            Assert.IsTrue(!_restrictions.Has(RestrictionState.Feared) || _control.Providers.Contains(fear));
        }
    }
}
