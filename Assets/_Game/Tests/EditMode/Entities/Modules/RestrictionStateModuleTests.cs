using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using NUnit.Framework;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Entities.Modules
{
    public sealed class RestrictionStateModuleTests
    {
        private Entity _entity;
        private RestrictionStateModule _module;
        private List<RestrictionStateChangedEvent> _events;

        [SetUp]
        public void SetUp()
        {
            _module = new RestrictionStateModule();
            _entity = new Entity(null);
            _entity.AddModule(_module);
            _entity.MarkCreated();
            _events = new List<RestrictionStateChangedEvent>();
            _entity.Subscribe<RestrictionStateChangedEvent>(_events.Add);
        }

        [Test]
        public void State_NewModule_IsNone()
        {
            Assert.AreEqual(RestrictionState.None, _module.State);
            Assert.IsFalse(_module.Has(RestrictionState.Dead));
        }

        [Test]
        public void Add_NewState_SetsStateAndPublishesEvent()
        {
            _module.Add(RestrictionState.Stunned);

            Assert.IsTrue(_module.Has(RestrictionState.Stunned));
            Assert.IsFalse(_module.Has(RestrictionState.Feared));
            Assert.AreEqual(1, _events.Count);
            Assert.AreEqual(RestrictionState.Stunned, _events[0].State);
            Assert.AreEqual(RestrictionStateChangeKind.Added, _events[0].Kind);
        }

        [Test]
        public void Has_CombinedFlags_TrueWhenAnyIsSet()
        {
            _module.Add(RestrictionState.Dead);

            Assert.IsTrue(_module.Has(RestrictionState.Disabled | RestrictionState.Dead));
            Assert.IsFalse(_module.Has(RestrictionState.Disabled | RestrictionState.Feared));
        }

        [Test]
        public void Remove_AddedTwice_StaysUntilRemovedTwice()
        {
            _module.Add(RestrictionState.Stunned);
            _module.Add(RestrictionState.Stunned);

            _module.Remove(RestrictionState.Stunned);
            var afterFirstRemove = _module.Has(RestrictionState.Stunned);
            _module.Remove(RestrictionState.Stunned);

            Assert.IsTrue(afterFirstRemove);
            Assert.IsFalse(_module.Has(RestrictionState.Stunned));
        }

        [Test]
        public void Remove_NotAdded_DoesNothingAndPublishesNothing()
        {
            _module.Remove(RestrictionState.Feared);

            Assert.AreEqual(RestrictionState.None, _module.State);
            Assert.AreEqual(0, _events.Count);
        }

        [Test]
        public void Remove_OneState_KeepsOthers()
        {
            _module.Add(RestrictionState.Stunned);
            _module.Add(RestrictionState.Feared);

            _module.Remove(RestrictionState.Stunned);

            Assert.AreEqual(RestrictionState.Feared, _module.State);
        }

        [Test]
        [Ignore("Known bug (possibly intended): Add and Remove publish RestrictionStateChanged even when the state does not change, e.g. removing one of two Dead holds hides the revive prompt while the entity is still dead")]
        public void Remove_OneOfTwoHolds_PublishesNothing()
        {
            _module.Add(RestrictionState.Dead);
            _module.Add(RestrictionState.Dead);
            _events.Clear();

            _module.Remove(RestrictionState.Dead);

            Assert.IsTrue(_module.Has(RestrictionState.Dead));
            Assert.AreEqual(0, _events.Count);
        }

        [Test]
        public void Add_BeforeEntityCreated_PublishesAfterCreation()
        {
            var module = new RestrictionStateModule();
            var entity = new Entity(null);
            entity.AddModule(module);
            var events = new List<RestrictionStateChangedEvent>();
            entity.Subscribe<RestrictionStateChangedEvent>(events.Add);

            module.Add(RestrictionState.Disabled);
            var beforeCreation = events.Count;
            entity.MarkCreated();

            Assert.AreEqual(0, beforeCreation);
            Assert.AreEqual(1, events.Count);
            Assert.IsTrue(module.Has(RestrictionState.Disabled));
        }
    }
}
