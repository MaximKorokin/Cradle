using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Locations;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Locations
{
    public sealed class WorldLocationServiceTests
    {
        private LocationTestContext _context;
        private LocationDefinition _camp;
        private LocationDefinition _meadows;
        private LocationEntranceDefinition _gate;

        [SetUp]
        public void SetUp()
        {
            _context = new LocationTestContext();
            _camp = _context.CreateLocation("Camp");
            _meadows = _context.CreateLocation("Meadows");
            _gate = _context.CreateEntrance("Gate");
            _context.Loader.SetEntrances(_meadows,
                (_context.CreateEntrance("Camp"), new Vector2(5f, 5f)),
                (_gate, new Vector2(7f, 1f)));
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void EnsureLoadedAsync_FirstLocation_LoadsSlotZeroAtZeroOrigin()
        {
            var location = _context.Service.EnsureLoadedAsync(_camp).Result;

            Assert.AreEqual(0, location.Slot);
            Assert.AreEqual(Vector2.zero, location.Origin);
            Assert.AreEqual((_camp, 0, Vector2.zero), _context.Loader.LoadCalls[0]);
            Assert.IsTrue(_context.Service.TryGetLoaded(_camp.Id, out var loaded));
            Assert.AreSame(location, loaded);
        }

        [Test]
        public void EnsureLoadedAsync_SecondLocation_LoadsNextSlotOneSpacingAway()
        {
            _context.Load(_camp);

            var location = _context.Service.EnsureLoadedAsync(_meadows).Result;

            Assert.AreEqual(1, location.Slot);
            Assert.AreEqual(new Vector2(1000f, 0f), location.Origin);
        }

        [Test]
        public void EnsureLoadedAsync_SameLocationWhileLoading_LoadsOnce()
        {
            _context.Loader.HoldLoads = true;

            var first = _context.Service.EnsureLoadedAsync(_camp);
            var second = _context.Service.EnsureLoadedAsync(_camp);
            _context.Loader.CompleteLoad(_camp);

            Assert.AreEqual(1, _context.Loader.LoadCalls.Count);
            Assert.AreSame(first.Result, second.Result);
        }

        [Test]
        public void EnsureLoadedAsync_LoadedLocation_ReturnsItWithoutLoading()
        {
            var location = _context.Load(_camp);

            var again = _context.Service.EnsureLoadedAsync(_camp).Result;

            Assert.AreSame(location, again);
            Assert.AreEqual(1, _context.Loader.LoadCalls.Count);
        }

        [Test]
        public void EnsureLoadedAsync_Loaded_PublishesLocationLoadedEventOnce()
        {
            var events = new List<LocationLoadedEvent>();
            _context.Bus.Subscribe<LocationLoadedEvent>(events.Add);

            var location = _context.Load(_camp);
            _context.Load(_camp);

            Assert.AreEqual(1, events.Count);
            Assert.AreSame(location, events[0].Location);
        }

        [Test]
        public void EnsureLoadedAsync_LoadFails_FreesSlotAndLoadsOnNextCall()
        {
            _context.Loader.FailingLocations.Add(_camp);

            var failed = _context.Service.EnsureLoadedAsync(_camp);
            _context.Loader.FailingLocations.Clear();
            var location = _context.Service.EnsureLoadedAsync(_camp).Result;

            Assert.IsTrue(failed.IsFaulted);
            Assert.AreEqual(0, location.Slot);
            Assert.AreEqual(2, _context.Loader.LoadCalls.Count);
            Assert.IsTrue(_context.Service.TryGetLoaded(_camp.Id, out _));
        }

        [Test]
        public void EnsureLoadedAsync_HeldLoadFails_FreesSlotForNextLocation()
        {
            _context.Loader.HoldLoads = true;

            var failed = _context.Service.EnsureLoadedAsync(_camp);
            _context.Loader.FailLoad(_camp, new InvalidOperationException("broken scene"));
            _context.Loader.HoldLoads = false;
            var location = _context.Service.EnsureLoadedAsync(_meadows).Result;

            Assert.IsTrue(failed.IsFaulted);
            Assert.AreEqual(0, location.Slot);
            Assert.IsFalse(_context.Service.TryGetLoaded(_camp.Id, out _));
        }

        [Test]
        public void PlaceEntity_FirstPlacement_SetsPositionLocationAndPublishesChangeFromNull()
        {
            _context.Load(_camp);
            var meadows = _context.Load(_meadows);
            var entity = _context.CreateEntity(OriginType.Root);
            var events = new List<EntityLocationChangedEvent>();
            _context.Bus.Subscribe<EntityLocationChangedEvent>(events.Add);

            _context.Service.PlaceEntity(entity, meadows, new LocationPlacement(_meadows, _gate.Id));

            Assert.AreEqual(new Vector2(1007f, 1f), entity.GetModule<SpatialModule>().Position);
            Assert.AreEqual(_meadows.Id, entity.GetModule<LocationModule>().CurrentLocationId);
            Assert.AreEqual(1, events.Count);
            Assert.AreSame(entity, events[0].Entity);
            Assert.IsNull(events[0].FromLocationId);
            Assert.AreEqual(_meadows.Id, events[0].ToLocationId);
        }

        [Test]
        public void IsLoaded_LoadedInstance_ReturnsTrue()
        {
            var camp = _context.Load(_camp);

            Assert.IsTrue(_context.Service.IsLoaded(camp));
        }

        [Test]
        public void IsLoaded_UnloadedInstance_ReturnsFalse()
        {
            var camp = _context.Load(_camp);
            _context.Service.Tick(LocationTestContext.UnloadDelay);

            Assert.IsFalse(_context.Service.IsLoaded(camp));
        }

        [Test]
        public void IsLoaded_InstanceOfEarlierLoad_ReturnsFalse()
        {
            var earlierCamp = _context.Load(_camp);
            _context.Service.Tick(LocationTestContext.UnloadDelay);
            _context.Load(_camp);

            Assert.IsFalse(_context.Service.IsLoaded(earlierCamp));
        }

        [Test]
        public void PlaceEntity_UnloadedLocation_ThrowsAndKeepsEntityOutOfIt()
        {
            var camp = _context.Load(_camp);
            _context.Service.Tick(LocationTestContext.UnloadDelay);
            var entity = _context.CreateEntity(OriginType.Root);

            var exception = Assert.Throws<InvalidOperationException>(() => _context.Service.PlaceEntity(entity, camp, new LocationPlacement(_camp)));

            StringAssert.Contains("is not the loaded one", exception.Message);
            Assert.IsNull(entity.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void PlaceEntity_LocationOfEarlierLoad_ThrowsAndKeepsEntityOutOfIt()
        {
            var earlierCamp = _context.Load(_camp);
            _context.Service.Tick(LocationTestContext.UnloadDelay);
            _context.Load(_camp);
            var entity = _context.CreateEntity(OriginType.Root);

            Assert.Throws<InvalidOperationException>(() => _context.Service.PlaceEntity(entity, earlierCamp, new LocationPlacement(_camp)));
            Assert.IsNull(entity.GetModule<LocationModule>().CurrentLocationId);
        }
    }
}
