using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Locations.Markers;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Locations
{
    public sealed class LocationRuntimeSystemTests
    {
        private readonly List<LocationRuntimeSystem> _systems = new();

        private LocationTestContext _context;
        private TestLocationRegistry _registry;
        private LocationDefinition _camp;
        private EntityDefinition _wolf;
        private EntitySpawnSpotDefinition _spotDefinition;
        private LocationInstance _location;
        private List<SpawnEntityRequest> _requests;

        [SetUp]
        public void SetUp()
        {
            _context = new LocationTestContext();
            _camp = _context.CreateLocation("Camp");
            _wolf = _context.CreateObject<EntityDefinition>();
            _wolf.name = "Wolf";
            _spotDefinition = _context.CreateObject<EntitySpawnSpotDefinition>();
            _spotDefinition.name = "Spot";
            var entries = new[] { new EntitySpawnEntry { EntityDefinition = _wolf, Count = 2, RespawnTime = 0f } };
            ItemTestContext.SetAutoProperty(_spotDefinition, nameof(EntitySpawnSpotDefinition.Entities), entries);
            ItemTestContext.SetAutoProperty(_spotDefinition, nameof(EntitySpawnSpotDefinition.Radius), 0f);
            ItemTestContext.SetAutoProperty(_spotDefinition, nameof(EntitySpawnSpotDefinition.RespawnEnabled), true);
            _location = CreateLocationInstance(1);
            _registry = new TestLocationRegistry();
            _registry.Loaded[_camp.Id] = _location;
            _requests = new List<SpawnEntityRequest>();
            _context.Bus.Subscribe<SpawnEntityRequest>(_requests.Add);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var system in _systems)
            {
                system.Dispose();
            }
            _systems.Clear();
            _context.Dispose();
        }

        [Test]
        public void LocationLoaded_OwnLocation_SpawnsEachFreeSlotAtSpotCenter()
        {
            CreateSystem(_location);

            _context.Bus.Publish(new LocationLoadedEvent(_location));

            Assert.AreEqual(2, _requests.Count);
            foreach (var request in _requests)
            {
                Assert.AreSame(_wolf, request.EntityDefinition);
                Assert.AreSame(_camp, request.Placement.Location);
                Assert.IsNull(request.Placement.EntranceId);
                Assert.AreEqual(new Vector2(3f, 4f), request.Placement.LocalPosition);
            }
        }

        [Test]
        public void LocationLoaded_OwnLocation_GivesSpawnsOriginSlotAndKey()
        {
            CreateSystem(_location);

            _context.Bus.Publish(new LocationLoadedEvent(_location));
            var first = Prepare(_requests[0]);
            var second = Prepare(_requests[1]);

            AssertOrigin(first, 0);
            AssertOrigin(second, 1);
            Assert.AreEqual(Key(0), first.GetModule<PersistenceModule>().PersistenceKey);
            Assert.AreEqual(Key(1), second.GetModule<PersistenceModule>().PersistenceKey);
        }

        [Test]
        public void LocationLoaded_ReloadedLocation_UsesSameKeys()
        {
            var firstSystem = CreateSystem(_location);
            _context.Bus.Publish(new LocationLoadedEvent(_location));
            var firstKeys = Keys(_requests);
            firstSystem.Dispose();
            _requests.Clear();
            var reloaded = CreateLocationInstance(0);
            _registry.Loaded[_camp.Id] = reloaded;
            CreateSystem(reloaded);

            _context.Bus.Publish(new LocationLoadedEvent(reloaded));

            CollectionAssert.AreEqual(firstKeys, Keys(_requests));
        }

        [Test]
        public void LocationLoaded_OtherLocation_SpawnsNothing()
        {
            CreateSystem(_location);
            var meadows = new LocationInstance(_context.CreateLocation("Meadows"), 0, Vector2.zero, Array.Empty<LocationEntranceMarker>(), null);

            _context.Bus.Publish(new LocationLoadedEvent(meadows));

            Assert.AreEqual(0, _requests.Count);
        }

        [Test]
        public void Tick_BeforeOwnLocationLoaded_SpawnsNothing()
        {
            var system = CreateSystem(_location);

            system.Tick(1f);

            Assert.AreEqual(0, _requests.Count);
        }

        [Test]
        public void EntityDied_OwnSpotEntity_FreesItsSlotForRespawn()
        {
            var system = CreateSystem(_location);
            _context.Bus.Publish(new LocationLoadedEvent(_location));
            var victim = Prepare(_requests[1]);

            _context.Bus.Publish(new EntityDiedEvent(victim, null));
            system.Tick(0f);

            Assert.AreEqual(3, _requests.Count);
            Assert.AreEqual(Key(1), Prepare(_requests[2]).GetModule<PersistenceModule>().PersistenceKey);
        }

        [Test]
        public void EntityDied_OtherSpotEntity_KeepsSlots()
        {
            var system = CreateSystem(_location);
            _context.Bus.Publish(new LocationLoadedEvent(_location));
            var victim = new Entity(_wolf);
            victim.AddModule(new OriginModule("spot-2", OriginType.SpawnSpot, 0));

            _context.Bus.Publish(new EntityDiedEvent(victim, null));
            system.Tick(0f);

            Assert.AreEqual(2, _requests.Count);
        }

        [Test]
        public void EntityDied_SameSpotIdInOtherLocation_KeepsSlots()
        {
            var system = CreateSystem(_location);
            _context.Bus.Publish(new LocationLoadedEvent(_location));
            var victim = new Entity(_wolf);
            victim.AddModule(new OriginModule("spot-1", OriginType.SpawnSpot, 1));
            var locationModule = new LocationModule();
            locationModule.SetCurrentLocation("other-location");
            victim.AddModule(locationModule);

            _context.Bus.Publish(new EntityDiedEvent(victim, null));
            system.Tick(0f);

            Assert.AreEqual(2, _requests.Count);
        }

        [Test]
        public void Tick_LocationUnloading_DoesNotRespawn()
        {
            var system = CreateSystem(_location);
            _context.Bus.Publish(new LocationLoadedEvent(_location));
            _context.Bus.Publish(new EntityDiedEvent(Prepare(_requests[1]), null));
            _registry.Loaded.Remove(_camp.Id);

            system.Tick(0f);

            Assert.AreEqual(2, _requests.Count);
        }

        private LocationRuntimeSystem CreateSystem(LocationInstance location)
        {
            var spot = _spotDefinition.CreateRuntime("spot-1", new Vector2(3f, 4f));
            var system = new LocationRuntimeSystem(_context.Bus, _registry, location, new[] { spot });
            _systems.Add(system);
            return system;
        }

        private LocationInstance CreateLocationInstance(int slot)
        {
            var origin = new Vector2(slot * LocationTestContext.LocationSpacing, 0f);
            return new LocationInstance(_camp, slot, origin, Array.Empty<LocationEntranceMarker>(), null);
        }

        private Entity Prepare(SpawnEntityRequest request)
        {
            var entity = new Entity(request.EntityDefinition);
            entity.AddModule(new PersistenceModule());
            var locationModule = new LocationModule();
            locationModule.SetCurrentLocation(request.Placement.Location.Id);
            entity.AddModule(locationModule);
            foreach (var preInitializer in request.PreInitializers)
            {
                preInitializer.PreInitialize(entity);
            }
            return entity;
        }

        private List<string> Keys(List<SpawnEntityRequest> requests)
        {
            var keys = new List<string>();
            foreach (var request in requests)
            {
                keys.Add(Prepare(request).GetModule<PersistenceModule>().PersistenceKey);
            }
            return keys;
        }

        private string Key(int slot)
        {
            return $"{_camp.Id}/spot-1/{_wolf.Id}/{slot}";
        }

        private static void AssertOrigin(Entity entity, int slot)
        {
            var origin = entity.GetModule<OriginModule>();
            Assert.AreEqual("spot-1", origin.OriginId);
            Assert.AreEqual(OriginType.SpawnSpot, origin.OriginType);
            Assert.AreEqual(slot, origin.SpawnSlot);
        }

        private sealed class TestLocationRegistry : ILocationRegistry
        {
            public Dictionary<string, LocationInstance> Loaded { get; } = new();

            public bool TryGetLoaded(string locationId, out LocationInstance location)
            {
                return Loaded.TryGetValue(locationId, out location);
            }

            public bool IsLoaded(LocationInstance location)
            {
                return Loaded.TryGetValue(location.Definition.Id, out var loadedLocation) && loadedLocation == location;
            }
        }
    }
}
