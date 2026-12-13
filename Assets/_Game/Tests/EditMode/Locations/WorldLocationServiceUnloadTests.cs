using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Locations;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Locations
{
    public sealed class WorldLocationServiceUnloadTests
    {
        private LocationTestContext _context;
        private LocationDefinition _camp;
        private LocationDefinition _meadows;
        private LocationInstance _campLocation;
        private List<DespawnEntityRequest> _despawns;

        [SetUp]
        public void SetUp()
        {
            _context = new LocationTestContext();
            _camp = _context.CreateLocation("Camp");
            _meadows = _context.CreateLocation("Meadows");
            _campLocation = _context.Load(_camp);
            _despawns = new List<DespawnEntityRequest>();
            _context.Bus.Subscribe<DespawnEntityRequest>(OnDespawnRequested);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void Tick_EmptyShorterThanDelay_KeepsLocationLoaded()
        {
            _context.Service.Tick(LocationTestContext.UnloadDelay - 0.1f);

            Assert.IsTrue(_context.Service.TryGetLoaded(_camp.Id, out _));
            Assert.AreEqual(0, _context.Loader.UnloadCalls.Count);
        }

        [Test]
        public void Tick_EmptyForDelay_DespawnsBoundEntitiesAndUnloads()
        {
            var mob = _context.CreateEntityIn(_campLocation, OriginType.SpawnSpot);
            var unloaded = new List<LocationUnloadedEvent>();
            _context.Bus.Subscribe<LocationUnloadedEvent>(unloaded.Add);

            _context.Service.Tick(LocationTestContext.UnloadDelay);

            Assert.AreEqual(1, _despawns.Count);
            Assert.AreSame(mob, _despawns[0].Entity);
            Assert.AreEqual(1, _context.Loader.UnloadCalls.Count);
            Assert.AreSame(_campLocation, _context.Loader.UnloadCalls[0]);
            Assert.AreEqual(1, unloaded.Count);
            Assert.AreSame(_campLocation, unloaded[0].Location);
            Assert.IsFalse(_context.Service.TryGetLoaded(_camp.Id, out _));
        }

        [Test]
        public void Tick_Unload_DespawnsWhileLocationIsRegistered()
        {
            _context.CreateEntityIn(_campLocation, OriginType.SpawnSpot);
            var registeredDuringDespawn = false;
            _context.Bus.Subscribe<DespawnEntityRequest>(request => registeredDuringDespawn = _context.Service.TryGetLoaded(_camp.Id, out _));

            _context.Service.Tick(LocationTestContext.UnloadDelay);

            Assert.IsTrue(registeredDuringDespawn);
        }

        [Test]
        public void Tick_EntityInOtherLocation_IsNotDespawned()
        {
            var meadows = _context.Load(_meadows);
            _context.CreateEntityIn(meadows, OriginType.Root);

            _context.Service.Tick(LocationTestContext.UnloadDelay);

            Assert.AreEqual(0, _despawns.Count);
            Assert.IsFalse(_context.Service.TryGetLoaded(_camp.Id, out _));
            Assert.IsTrue(_context.Service.TryGetLoaded(_meadows.Id, out _));
        }

        [Test]
        public void Tick_UnboundEntityInLocation_KeepsItLoaded()
        {
            _context.CreateEntityIn(_campLocation, OriginType.Root);

            _context.Service.Tick(LocationTestContext.UnloadDelay * 10f);

            Assert.IsTrue(_context.Service.TryGetLoaded(_camp.Id, out _));
            Assert.AreEqual(0, _despawns.Count);
        }

        [Test]
        public void Tick_DeadUnboundEntityInLocation_KeepsItLoaded()
        {
            var player = _context.CreateEntityIn(_campLocation, OriginType.Root);
            var restrictions = new RestrictionStateModule();
            player.AddModule(restrictions);
            restrictions.Add(RestrictionState.Dead);

            _context.Service.Tick(LocationTestContext.UnloadDelay * 10f);

            Assert.IsTrue(_context.Service.TryGetLoaded(_camp.Id, out _));
        }

        [Test]
        public void Tick_BoundEntityPlacedDuringDelay_DoesNotRestartDelay()
        {
            _context.Service.Tick(6f);
            _context.CreateEntityIn(_campLocation, OriginType.SpawnSpot);

            _context.Service.Tick(4f);

            Assert.IsFalse(_context.Service.TryGetLoaded(_camp.Id, out _));
        }

        [Test]
        public void Tick_UnboundEntityLeaves_CountsDelayFromLeaving()
        {
            var player = _context.CreateEntityIn(_campLocation, OriginType.Root);
            _context.Service.Tick(LocationTestContext.UnloadDelay);

            var move = _context.Service.MoveEntityAsync(player, new LocationPlacement(_meadows));
            _context.Service.Tick(LocationTestContext.UnloadDelay - 0.1f);
            var loadedBeforeDelay = _context.Service.TryGetLoaded(_camp.Id, out _);
            _context.Service.Tick(0.1f);

            Assert.IsFalse(move.IsFaulted);
            Assert.IsTrue(loadedBeforeDelay);
            Assert.IsFalse(_context.Service.TryGetLoaded(_camp.Id, out _));
            Assert.IsTrue(_context.Service.TryGetLoaded(_meadows.Id, out _));
        }

        [Test]
        public void Tick_UnboundEntityRemoved_CountsDelayFromRemoval()
        {
            var player = _context.CreateEntityIn(_campLocation, OriginType.Root);
            _context.Service.Tick(LocationTestContext.UnloadDelay);

            _context.Entities.Remove(player.Id);
            _context.Service.Tick(LocationTestContext.UnloadDelay - 0.1f);
            var loadedBeforeDelay = _context.Service.TryGetLoaded(_camp.Id, out _);
            _context.Service.Tick(0.1f);

            Assert.IsTrue(loadedBeforeDelay);
            Assert.IsFalse(_context.Service.TryGetLoaded(_camp.Id, out _));
        }

        [Test]
        public void Tick_RemovedBoundEntity_IsNotDespawned()
        {
            var mob = _context.CreateEntityIn(_campLocation, OriginType.SpawnSpot);
            _context.Entities.Remove(mob.Id);

            _context.Service.Tick(LocationTestContext.UnloadDelay);

            Assert.AreEqual(0, _despawns.Count);
            Assert.IsFalse(_context.Service.TryGetLoaded(_camp.Id, out _));
        }

        [Test]
        public void Tick_BoundEntityPlacedInOtherLocation_IsNotDespawned()
        {
            var meadows = _context.Load(_meadows);
            _context.CreateEntityIn(meadows, OriginType.Root);
            var mob = _context.CreateEntityIn(_campLocation, OriginType.SpawnSpot);
            _context.Service.PlaceEntity(mob, meadows, new LocationPlacement(_meadows));

            _context.Service.Tick(LocationTestContext.UnloadDelay);

            Assert.AreEqual(0, _despawns.Count);
            Assert.IsFalse(_context.Service.TryGetLoaded(_camp.Id, out _));
        }

        [Test]
        public void Tick_Unload_DespawnsEveryBoundEntity()
        {
            var first = _context.CreateEntityIn(_campLocation, OriginType.SpawnSpot);
            var second = _context.CreateEntityIn(_campLocation, OriginType.SpawnSpot);

            _context.Service.Tick(LocationTestContext.UnloadDelay);

            CollectionAssert.AreEquivalent(new[] { first, second }, _despawns.Select(despawn => despawn.Entity));
        }

        [Test]
        public void Tick_EntityPlacedDuringUnload_LogsWarningAndUnloads()
        {
            _context.CreateEntityIn(_campLocation, OriginType.SpawnSpot);
            _context.Bus.Subscribe<DespawnEntityRequest>(request => _context.CreateEntityIn(_campLocation, OriginType.SpawnSpot));

            LogAssert.Expect(LogType.Warning, new Regex("is left in location 'Camp' when the location unloads"));
            _context.Service.Tick(LocationTestContext.UnloadDelay);

            Assert.AreEqual(1, _despawns.Count);
            Assert.IsFalse(_context.Service.TryGetLoaded(_camp.Id, out _));
        }

        [Test]
        public void Tick_UnloadingLocation_UnloadsOnce()
        {
            _context.Loader.HoldUnloads = true;

            _context.Service.Tick(LocationTestContext.UnloadDelay);
            _context.Service.Tick(LocationTestContext.UnloadDelay);

            Assert.AreEqual(1, _context.Loader.UnloadCalls.Count);
        }

        [Test]
        public void EnsureLoadedAsync_WhileUnloading_LoadsAfterUnloadFinishes()
        {
            _context.Loader.HoldUnloads = true;
            _context.Service.Tick(LocationTestContext.UnloadDelay);

            var load = _context.Service.EnsureLoadedAsync(_camp);
            var loadCallsWhileUnloading = _context.Loader.LoadCalls.Count;
            _context.Loader.CompleteUnload(_camp);

            Assert.AreEqual(1, loadCallsWhileUnloading);
            Assert.AreEqual(2, _context.Loader.LoadCalls.Count);
            Assert.IsTrue(load.IsCompleted);
            Assert.AreNotSame(_campLocation, load.Result);
            Assert.IsTrue(_context.Service.TryGetLoaded(_camp.Id, out _));
        }

        [Test]
        public void Tick_AfterUnload_FreesSlotForNextLocation()
        {
            _context.Service.Tick(LocationTestContext.UnloadDelay);

            var meadows = _context.Load(_meadows);

            Assert.AreEqual(0, meadows.Slot);
        }

        [Test]
        public void Tick_UnloadFails_LogsExceptionAndKeepsSlotTaken()
        {
            _context.Loader.FailingUnloads.Add(_camp);

            LogAssert.Expect(LogType.Exception, new Regex("failed to unload"));
            _context.Service.Tick(LocationTestContext.UnloadDelay);
            var meadows = _context.Load(_meadows);

            Assert.IsFalse(_context.Service.TryGetLoaded(_camp.Id, out _));
            Assert.AreEqual(1, meadows.Slot);
        }

        /// <summary>Records the request and removes the entity from the repository, as a despawn in the game does.</summary>
        private void OnDespawnRequested(DespawnEntityRequest request)
        {
            _despawns.Add(request);
            _context.Entities.Remove(request.Entity.Id);
        }
    }
}
