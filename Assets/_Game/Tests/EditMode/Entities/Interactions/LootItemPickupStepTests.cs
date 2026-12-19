using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Interactions;
using Assets._Game.Scripts.Entities.Interactions.Steps;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using NUnit.Framework;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Entities.Interactions
{
    public sealed class LootItemPickupStepTests
    {
        private GlobalEventBus _bus;
        private Entity _picker;
        private Entity _loot;
        private LootItemPickupStep _step;
        private List<LootPickupRequest> _requests;
        private bool _pickupResult;

        [SetUp]
        public void SetUp()
        {
            _bus = new GlobalEventBus();
            _picker = new Entity(null);
            _loot = new Entity(null);
            _step = new LootItemPickupStep(_bus);
            _requests = new List<LootPickupRequest>();
            _bus.Subscribe<LootPickupRequest>(OnPickupRequested);
        }

        [Test]
        public void Tick_PickupSucceeds_RequestsPickupAndCompletes()
        {
            _pickupResult = true;
            var context = new InteractionContext(_picker, _loot, null);
            _step.Start(context);

            var status = _step.Tick(context, 0f);

            Assert.AreEqual(StepStatus.Completed, status);
            Assert.AreEqual(1, _requests.Count);
            Assert.AreSame(_picker, _requests[0].Picker);
            Assert.AreSame(_loot, _requests[0].Loot);
        }

        [Test]
        public void Tick_PickupFails_Fails()
        {
            _pickupResult = false;
            var context = new InteractionContext(_picker, _loot, null);
            _step.Start(context);

            var status = _step.Tick(context, 0f);

            Assert.AreEqual(StepStatus.Failed, status);
        }

        private void OnPickupRequested(LootPickupRequest request)
        {
            _requests.Add(request);
            request.OnCompleted(_pickupResult);
        }
    }
}
