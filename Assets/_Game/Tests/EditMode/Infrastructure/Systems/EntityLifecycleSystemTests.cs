using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Locations;
using Assets._Game.Tests.EditMode.Locations;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class EntityLifecycleSystemTests
    {
        private LocationTestContext _context;
        private FakeEntityViewSpawner _views;
        private EntityLifecycleSystem _system;
        private EntityDefinition _wolf;
        private LocationDefinition _camp;
        private List<Entity> _spawned;

        [SetUp]
        public void SetUp()
        {
            _context = new LocationTestContext();
            _views = new FakeEntityViewSpawner();
            var entityFactory = new EntityFactory(Array.Empty<IEntityModuleFactory>(), Array.Empty<IEntityModulePersistence>());
            _system = new EntityLifecycleSystem(_context.Bus, _context.Entities, entityFactory, _views);

            _wolf = _context.CreateObject<EntityDefinition>();
            _wolf.name = "Wolf";
            _camp = _context.CreateLocation("Camp");

            _spawned = new List<Entity>();
            _context.Bus.Subscribe<EntitySpawnedEvent>(e => _spawned.Add(e.Entity));
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            _context.Dispose();
        }

        [Test]
        public void SpawnRequest_LocationLoaded_SpawnsAtOnceAtPlacement()
        {
            _context.Load(_context.CreateLocation("Meadows"));
            _context.Load(_camp);

            _context.Bus.Publish(new SpawnEntityRequest(_wolf, new LocationPlacement(_camp, null, new Vector2(2f, 3f)), new IEntityPreInitializer[] { new SpatialModulesPreInitializer() }));

            Assert.AreEqual(1, _spawned.Count);
            var wolf = _spawned[0];
            Assert.IsTrue(_context.Entities.Contains(wolf.Id));
            Assert.AreEqual(new Vector2(1002f, 3f), wolf.GetModule<SpatialModule>().Position);
            Assert.AreEqual(_camp.Id, wolf.GetModule<LocationModule>().CurrentLocationId);
            CollectionAssert.AreEqual(new[] { wolf }, _views.Spawned);
        }

        [Test]
        public void SpawnRequest_LocationLoaded_CreatesEntityBeforePlacingIt()
        {
            _context.Load(_camp);
            var createdEntitiesWhenPlaced = new List<bool>();
            _context.Bus.Subscribe<EntityLocationChangedEvent>(e => createdEntitiesWhenPlaced.Add(e.Entity.IsCreated && _context.Entities.Contains(e.Entity.Id)));

            _context.Bus.Publish(new SpawnEntityRequest(_wolf, new LocationPlacement(_camp), new IEntityPreInitializer[] { new SpatialModulesPreInitializer() }));

            CollectionAssert.AreEqual(new[] { true }, createdEntitiesWhenPlaced);
        }

        [Test]
        public void SpawnRequest_LocationLoading_SpawnsAfterLoad()
        {
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new SpawnEntityRequest(_wolf, new LocationPlacement(_camp, null, new Vector2(2f, 3f)), new IEntityPreInitializer[] { new SpatialModulesPreInitializer() }));
            var spawnedWhileLoading = _spawned.Count;
            var entitiesWhileLoading = _context.Entities.All.Count;
            _context.Loader.CompleteLoad(_camp);

            Assert.AreEqual(0, spawnedWhileLoading);
            Assert.AreEqual(0, entitiesWhileLoading);
            Assert.AreEqual(1, _spawned.Count);
            Assert.AreEqual(_camp.Id, _spawned[0].GetModule<LocationModule>().CurrentLocationId);
            Assert.AreEqual(new Vector2(2f, 3f), _spawned[0].GetModule<SpatialModule>().Position);
        }

        [Test]
        public void SpawnRequest_LocationFailsToLoad_DisposesEntityAndLogsError()
        {
            _context.Loader.FailingLocations.Add(_camp);
            var preInitializer = new SpatialModulesPreInitializer();

            LogAssert.Expect(LogType.Error, new Regex("cannot move to location 'Camp' because the location failed to load"));
            LogAssert.Expect(LogType.Warning, new Regex("'Wolf' is not spawned because it could not be placed in location 'Camp'"));
            _context.Bus.Publish(new SpawnEntityRequest(_wolf, new LocationPlacement(_camp), new IEntityPreInitializer[] { preInitializer }));

            Assert.AreEqual(0, _spawned.Count);
            Assert.AreEqual(0, _context.Entities.All.Count);
            CollectionAssert.IsEmpty(_views.Spawned);
            CollectionAssert.IsEmpty(preInitializer.Entity.Modules);
        }

        [Test]
        public void SpawnRequest_LocationUnloadsRightAfterLoad_DisposesEntityAndLogsError()
        {
            _context.Loader.HoldLoads = true;
            _context.Bus.Subscribe<LocationLoadedEvent>(e => _context.Service.Tick(LocationTestContext.UnloadDelay));
            var preInitializer = new SpatialModulesPreInitializer();

            _context.Bus.Publish(new SpawnEntityRequest(_wolf, new LocationPlacement(_camp), new IEntityPreInitializer[] { preInitializer }));
            LogAssert.Expect(LogType.Error, new Regex("cannot move to location 'Camp' because the location unloaded"));
            LogAssert.Expect(LogType.Warning, new Regex("'Wolf' is not spawned because it could not be placed in location 'Camp'"));
            _context.Loader.CompleteLoad(_camp);

            Assert.AreEqual(0, _spawned.Count);
            Assert.AreEqual(0, _context.Entities.All.Count);
            CollectionAssert.IsEmpty(_views.Spawned);
            CollectionAssert.IsEmpty(preInitializer.Entity.Modules);
        }

        [Test]
        public void SpawnRequest_Spawned_ReportsEntityToCallback()
        {
            _context.Load(_camp);
            var results = new List<Entity>();

            _context.Bus.Publish(new SpawnEntityRequest(_wolf, new LocationPlacement(_camp), new IEntityPreInitializer[] { new SpatialModulesPreInitializer() }, null, results.Add));

            Assert.AreEqual(1, _spawned.Count);
            CollectionAssert.AreEqual(new[] { _spawned[0] }, results);
        }

        [Test]
        public void SpawnRequest_NotPlaced_ReportsNullToCallback()
        {
            _context.Loader.FailingLocations.Add(_camp);
            var results = new List<Entity>();

            LogAssert.Expect(LogType.Error, new Regex("because the location failed to load"));
            LogAssert.Expect(LogType.Warning, new Regex("is not spawned"));
            _context.Bus.Publish(new SpawnEntityRequest(_wolf, new LocationPlacement(_camp), new IEntityPreInitializer[] { new SpatialModulesPreInitializer() }, null, results.Add));

            CollectionAssert.AreEqual(new Entity[] { null }, results);
        }

        [Test]
        public void SpawnRequest_PostInitializerThrows_LogsExceptionAndReportsNull()
        {
            _context.Load(_camp);
            var results = new List<Entity>();

            LogAssert.Expect(LogType.Exception, new Regex("post-initializer failed"));
            Entity addedEntity = null;
            _context.Entities.Added += entity => addedEntity = entity;

            LogAssert.Expect(LogType.Warning, new Regex("'Wolf' is not spawned"));
            _context.Bus.Publish(new SpawnEntityRequest(_wolf, new LocationPlacement(_camp), new IEntityPreInitializer[] { new SpatialModulesPreInitializer() }, new IEntityPostInitializer[] { new ThrowingPostInitializer() }, results.Add));

            CollectionAssert.AreEqual(new Entity[] { null }, results);
            Assert.AreEqual(0, _spawned.Count);
            Assert.IsNotNull(addedEntity);
            Assert.IsFalse(_context.Entities.Contains(addedEntity.Id));
        }

        [Test]
        public void SpawnRequest_Any_PublishesNoLocationTransitionRequest()
        {
            var transitions = new List<LocationTransitionRequest>();
            _context.Bus.Subscribe<LocationTransitionRequest>(transitions.Add);
            _context.Load(_camp);

            _context.Bus.Publish(new SpawnEntityRequest(_wolf, new LocationPlacement(_camp), new IEntityPreInitializer[] { new SpatialModulesPreInitializer() }));

            Assert.AreEqual(1, _spawned.Count);
            CollectionAssert.IsEmpty(transitions);
        }

        private sealed class SpatialModulesPreInitializer : IEntityPreInitializer
        {
            public Entity Entity { get; private set; }

            public void PreInitialize(Entity entity)
            {
                Entity = entity;
                entity.AddModule(new LocationModule());
                entity.AddModule(new SpatialModule());
            }
        }

        private sealed class ThrowingPostInitializer : IEntityPostInitializer
        {
            public void PostInitialize(Entity entity)
            {
                throw new InvalidOperationException("post-initializer failed");
            }
        }

        private sealed class FakeEntityViewSpawner : IEntityViewSpawner
        {
            public List<Entity> Spawned { get; } = new();

            public void SpawnEntityView(Entity entity)
            {
                Spawned.Add(entity);
            }

            public void DespawnEntityView(Entity entity)
            {
                Spawned.Remove(entity);
            }
        }
    }
}
