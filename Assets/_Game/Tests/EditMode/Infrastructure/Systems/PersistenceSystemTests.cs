using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.UI.Windows;
using Assets._Game.Tests.EditMode.Entities;
using Assets._Game.Tests.EditMode.Infrastructure.Persistence;
using Assets._Game.Tests.EditMode.Items;
using Assets._Game.Tests.EditMode.Locations;
using NUnit.Framework;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class PersistenceSystemTests
    {
        private const string SaveName = "slot";

        private LocationTestContext _context;
        private GameSaveRepository _repository;
        private TestEntityDefinitionCatalog _entityDefinitions;
        private TestLocationCatalog _locations;
        private EntityDefinition _hero;
        private LocationDefinition _camp;
        private LocationDefinition _meadows;
        private LocationEntranceDefinition _campGate;
        private PersistenceSystem _system;
        private List<string> _events;
        private List<SpawnEntityRequest> _requests;

        [SetUp]
        public void SetUp()
        {
            _context = new LocationTestContext();
            _repository = new GameSaveRepository(new InMemorySaveStorage(), new JsonSaveSerializer());
            _hero = _context.CreateObject<EntityDefinition>();
            _hero.name = "Hero";
            _entityDefinitions = new TestEntityDefinitionCatalog();
            _entityDefinitions.Register(_hero);
            _camp = _context.CreateLocation("Camp");
            _meadows = _context.CreateLocation("Meadows");
            _campGate = _context.CreateEntrance("CampGate");
            _locations = new TestLocationCatalog();
            _locations.Register(_camp);
            _locations.Register(_meadows);

            var newGameConfig = _context.CreateObject<NewGameConfig>();
            ItemTestContext.SetAutoProperty(newGameConfig, nameof(NewGameConfig.PlayerEntityDefinition), _hero);
            ItemTestContext.SetAutoProperty(newGameConfig, nameof(NewGameConfig.LocationTransitionDefinition), _context.CreateTransition(_camp, _campGate));

            _system = new PersistenceSystem(
                _context.Bus,
                _context.Entities,
                new SaveService(_repository, null),
                newGameConfig,
                new PlayerContext(null, _context.Entities),
                _entityDefinitions,
                _locations,
                _context.Service);

            _events = new List<string>();
            _requests = new List<SpawnEntityRequest>();
            _context.Bus.Subscribe<SpawnEntityRequest>(request =>
            {
                _requests.Add(request);
                _events.Add("spawn");
            });
            _context.Bus.Subscribe<GameLoadedEvent>(e => _events.Add("loaded"));
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            _context.Dispose();
        }

        [Test]
        public void LoadGame_NoSave_SpawnsPlayerAtNewGameEntrance()
        {
            _context.Bus.Publish(new LoadGameRequest(SaveName));

            Assert.AreEqual(1, _requests.Count);
            AssertNewGamePlacement(_requests[0].Placement);
            AssertPlayerSpawn(_requests[0]);
            var entity = Prepare(_requests[0]);
            Assert.AreEqual("Hero_0", entity.GetModule<PersistenceModule>().PersistenceKey);
            CollectionAssert.AreEqual(new[] { "spawn", "loaded" }, _events);
        }

        [Test]
        public void LoadGame_SaveWithoutRootRecords_StartsNewGame()
        {
            StoreSave(("camp/spot-1/chest/0", Record("chest", OriginType.SpawnSpot, _camp.Id, Vector2.zero)));

            _context.Bus.Publish(new LoadGameRequest(SaveName));

            Assert.AreEqual(1, _requests.Count);
            AssertNewGamePlacement(_requests[0].Placement);
            AssertPlayerSpawn(_requests[0]);
        }

        [Test]
        public void LoadGame_RootRecord_SpawnsAtSavedLocalPositionWithItsKey()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));

            _context.Bus.Publish(new LoadGameRequest(SaveName));

            Assert.AreEqual(1, _requests.Count);
            var placement = _requests[0].Placement;
            Assert.AreSame(_meadows, placement.Location);
            Assert.AreEqual(new Vector2(3f, 4f), placement.LocalPosition);
            AssertPlayerSpawn(_requests[0]);
            Assert.AreEqual("Player_0", Prepare(_requests[0]).GetModule<PersistenceModule>().PersistenceKey);
            CollectionAssert.AreEqual(new[] { "spawn", "loaded" }, _events);
        }

        [Test]
        public void LoadGame_RootRecordInUnknownLocation_UsesNewGamePlacement()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, "missing", new Vector2(3f, 4f))));

            _context.Bus.Publish(new LoadGameRequest(SaveName));

            Assert.AreEqual(1, _requests.Count);
            AssertNewGamePlacement(_requests[0].Placement);
        }

        [Test]
        public void LoadGame_RootRecordWithUnknownDefinition_SkipsIt()
        {
            StoreSave(
                ("Companion_0", Record("unknown", OriginType.Root, _camp.Id, Vector2.zero)),
                ("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));

            LogAssert.Expect(LogType.Warning, new Regex("unknown entity definition 'unknown'"));
            _context.Bus.Publish(new LoadGameRequest(SaveName));

            Assert.AreEqual(1, _requests.Count);
            Assert.AreSame(_hero, _requests[0].EntityDefinition);
        }

        [Test]
        public void LoadGame_OnlyUnknownRootRecords_StartsNewGame()
        {
            StoreSave(("Companion_0", Record("unknown", OriginType.Root, _camp.Id, Vector2.zero)));

            LogAssert.Expect(LogType.Warning, new Regex("unknown entity definition 'unknown'"));
            _context.Bus.Publish(new LoadGameRequest(SaveName));

            Assert.AreEqual(1, _requests.Count);
            AssertNewGamePlacement(_requests[0].Placement);
            AssertPlayerSpawn(_requests[0]);
        }

        [Test]
        public void LoadGame_RootLocationFailsToLoad_FallsBackToNewGameLocation()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));
            _context.Loader.FailingLocations.Add(_meadows);

            LogAssert.Expect(LogType.Error, new Regex("Meadows"));
            _context.Bus.Publish(new LoadGameRequest(SaveName));

            Assert.AreEqual(1, _requests.Count);
            AssertNewGamePlacement(_requests[0].Placement);
            Assert.AreEqual("Player_0", Prepare(_requests[0]).GetModule<PersistenceModule>().PersistenceKey);
            CollectionAssert.AreEqual(new[] { "spawn", "loaded" }, _events);
        }

        [Test]
        public void LoadGame_NewGameLocationFailsToo_LogsErrorAndPublishesGameLoaded()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));
            _context.Loader.FailingLocations.Add(_meadows);
            _context.Loader.FailingLocations.Add(_camp);

            LogAssert.Expect(LogType.Error, new Regex("Meadows"));
            LogAssert.Expect(LogType.Error, new Regex("Camp"));
            _context.Bus.Publish(new LoadGameRequest(SaveName));

            Assert.AreEqual(0, _requests.Count);
            CollectionAssert.AreEqual(new[] { "loaded" }, _events);
        }

        [Test]
        public void LoadGame_RootLocationLoading_PublishesGameLoadedAfterSpawn()
        {
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new LoadGameRequest(SaveName));
            var eventsWhileLoading = _events.Count;
            _context.Loader.CompleteLoad(_camp);

            Assert.AreEqual(0, eventsWhileLoading);
            CollectionAssert.AreEqual(new[] { "spawn", "loaded" }, _events);
        }

        private void StoreSave(params (string Key, EntitySave Save)[] records)
        {
            var entitySaves = new Dictionary<string, EntitySave>();
            foreach (var record in records)
            {
                entitySaves[record.Key] = record.Save;
            }
            _repository.Save(SaveName, new GameSave
            {
                EntitySaves = entitySaves,
                WindowSaves = new Dictionary<WindowId, WindowSave>(),
            });
        }

        private static EntitySave Record(string definitionId, OriginType originType, string locationId, Vector2 position)
        {
            return new EntitySave
            {
                DefinitionId = definitionId,
                OriginSave = new OriginSave { OriginId = string.Empty, OriginType = originType },
                LocationSave = new LocationSave { LocationId = locationId, Position = position },
            };
        }

        private static Entity Prepare(SpawnEntityRequest request)
        {
            var entity = new Entity(request.EntityDefinition);
            entity.AddModule(new PersistenceModule("Hero_0"));
            foreach (var preInitializer in request.PreInitializers)
            {
                preInitializer.PreInitialize(entity);
            }
            return entity;
        }

        private void AssertNewGamePlacement(LocationPlacement placement)
        {
            Assert.AreSame(_camp, placement.Location);
            Assert.AreEqual(_campGate.Id, placement.EntranceId);
            Assert.IsNull(placement.LocalPosition);
        }

        private void AssertPlayerSpawn(SpawnEntityRequest request)
        {
            Assert.AreSame(_hero, request.EntityDefinition);
            Assert.AreEqual(OriginType.Root, Prepare(request).GetModule<OriginModule>().OriginType);
            Assert.AreEqual(1, request.PostInitializers.Length);
            Assert.IsInstanceOf<PlayerEntityPostInitializer>(request.PostInitializers[0]);
        }
    }
}
