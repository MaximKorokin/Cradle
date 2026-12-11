using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class ControlSystemTests
    {
        private ControlSystem _system;
        private ControlModule _control;

        [SetUp]
        public void SetUp()
        {
            var entities = new EntityRepository();
            _system = new ControlSystem(new GlobalEventBus(), entities, null);

            var entity = new Entity(null);
            _control = new ControlModule();
            entity.AddModule(_control);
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

        private sealed class StubProvider : IControlProvider
        {
            public int ResetCount { get; private set; }

            public ControlPriority Priority => ControlPriority.BaseAI;
            public ControlMask Mask => ControlMask.All;
            public bool IsPersisted { get; }

            public StubProvider(bool isPersisted)
            {
                IsPersisted = isPersisted;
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
