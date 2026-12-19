using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Locations;
using Assets._Game.Tests.EditMode.Entities;
using Assets._Game.Tests.EditMode.Infrastructure.Persistence;
using Assets._Game.Tests.EditMode.Items;
using Assets._Game.Tests.EditMode.Locations;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class PersistenceSystemTests
    {
        private const string SaveSlotKey = "Save_0";

        private LocationTestContext _context;
        private SaveSlotTestContext _saveSlots;
        private TestEntityDefinitionCatalog _entityDefinitions;
        private LocationCatalog _locations;
        private EntityDefinition _hero;
        private LocationDefinition _camp;
        private LocationDefinition _meadows;
        private LocationEntranceDefinition _campGate;
        private PersistenceSystem _system;
        private List<string> _events;
        private List<SpawnEntityRequest> _requests;
        private HashSet<LocationDefinition> _failingSpawnLocations;
        private bool _holdSpawns;
        private bool _throwOnSpawn;
        private List<SpawnEntityRequest> _heldSpawns;

        [SetUp]
        public void SetUp()
        {
            _context = new LocationTestContext();
            _saveSlots = new SaveSlotTestContext(1);
            _hero = _context.CreateObject<EntityDefinition>();
            _hero.name = "Hero";
            _entityDefinitions = new TestEntityDefinitionCatalog();
            _entityDefinitions.Register(_hero);
            _camp = _context.CreateLocation("Camp");
            _meadows = _context.CreateLocation("Meadows");
            _campGate = _context.CreateEntrance("CampGate");
            _locations = TestLocationCatalog.Create(_camp, _meadows);

            var newGameConfig = _context.CreateObject<NewGameConfig>();
            ItemTestContext.SetAutoProperty(newGameConfig, nameof(NewGameConfig.PlayerEntityDefinition), _hero);
            ItemTestContext.SetAutoProperty(newGameConfig, nameof(NewGameConfig.LocationTransitionDefinition), _context.CreateTransition(_camp, _campGate));

            _system = new PersistenceSystem(
                _context.Bus,
                _context.Entities,
                new SaveService(_saveSlots.CreateSaveSlotService(), null),
                newGameConfig,
                new PlayerContext(null, _context.Entities),
                _entityDefinitions,
                _locations);

            _events = new List<string>();
            _requests = new List<SpawnEntityRequest>();
            _failingSpawnLocations = new HashSet<LocationDefinition>();
            _holdSpawns = false;
            _throwOnSpawn = false;
            _heldSpawns = new List<SpawnEntityRequest>();
            _context.Bus.Subscribe<SpawnEntityRequest>(request =>
            {
                _requests.Add(request);
                if (_throwOnSpawn)
                {
                    throw new InvalidOperationException("spawn handler failure");
                }
                if (_holdSpawns)
                {
                    _heldSpawns.Add(request);
                    return;
                }
                AnswerSpawn(request);
            });
            _context.Bus.Subscribe<GameLoadedEvent>(e => _events.Add("loaded"));
            _context.Bus.Subscribe<GameLoadFailedEvent>(e => _events.Add("failed"));
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            _context.Dispose();
            _saveSlots.Dispose();
        }

        [Test]
        public void LoadGame_NoSave_SpawnsPlayerWithNewKeyAtNewGameEntrance()
        {
            _context.Bus.Publish(new LoadGameRequest());

            Assert.AreEqual(1, _requests.Count);
            AssertNewGamePlacement(_requests[0].Placement);
            AssertPlayerSpawn(_requests[0]);
            Assert.IsTrue(Prepare(_requests[0]).GetModule<PersistenceModule>().HasKey);
            CollectionAssert.AreEqual(new[] { "spawn", "loaded" }, _events);
        }

        [Test]
        public void LoadGame_SaveWithoutRootRecords_StartsNewGame()
        {
            StoreSave(("camp/spot-1/chest/0", Record("chest", OriginType.SpawnSpot, _camp.Id, Vector2.zero)));

            _context.Bus.Publish(new LoadGameRequest());

            Assert.AreEqual(1, _requests.Count);
            AssertNewGamePlacement(_requests[0].Placement);
            AssertPlayerSpawn(_requests[0]);
        }

        [Test]
        public void LoadGame_RootRecord_SpawnsAtSavedLocalPositionWithItsKey()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));

            _context.Bus.Publish(new LoadGameRequest());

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

            _context.Bus.Publish(new LoadGameRequest());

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
            _context.Bus.Publish(new LoadGameRequest());

            Assert.AreEqual(1, _requests.Count);
            Assert.AreSame(_hero, _requests[0].EntityDefinition);
        }

        [Test]
        public void LoadGame_OnlyUnknownRootRecords_StartsNewGame()
        {
            StoreSave(("Companion_0", Record("unknown", OriginType.Root, _camp.Id, Vector2.zero)));

            LogAssert.Expect(LogType.Warning, new Regex("unknown entity definition 'unknown'"));
            _context.Bus.Publish(new LoadGameRequest());

            Assert.AreEqual(1, _requests.Count);
            AssertNewGamePlacement(_requests[0].Placement);
            AssertPlayerSpawn(_requests[0]);
        }

        [Test]
        public void LoadGame_RootDoesNotSpawnAtSavedPlace_SpawnsItAtNewGameEntrance()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));
            _failingSpawnLocations.Add(_meadows);

            LogAssert.Expect(LogType.Warning, new Regex("did not spawn in location 'Meadows'"));
            _context.Bus.Publish(new LoadGameRequest());

            Assert.AreEqual(2, _requests.Count);
            AssertNewGamePlacement(_requests[1].Placement);
            AssertPlayerSpawn(_requests[1]);
            Assert.AreEqual("Player_0", Prepare(_requests[1]).GetModule<PersistenceModule>().PersistenceKey);
            CollectionAssert.AreEqual(new[] { "spawn", "loaded" }, _events);
        }

        [Test]
        public void LoadGame_RootDoesNotSpawnAtNewGameEntranceEither_LogsErrorAndPublishesGameLoadFailed()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));
            _failingSpawnLocations.Add(_meadows);
            _failingSpawnLocations.Add(_camp);

            LogAssert.Expect(LogType.Warning, new Regex("did not spawn in location 'Meadows'"));
            LogAssert.Expect(LogType.Error, new Regex("did not spawn at the new game location 'Camp' either"));
            _context.Bus.Publish(new LoadGameRequest());

            Assert.AreEqual(2, _requests.Count);
            CollectionAssert.AreEqual(new[] { "failed" }, _events);
        }

        [Test]
        public void LoadGame_UnreadableSave_PublishesGameLoadFailedWithoutSpawning()
        {
            _saveSlots.Storage.SaveText(SaveSlotKey, "{ not json");

            LogAssert.Expect(LogType.Warning, new Regex("cannot be read"));
            _context.Bus.Publish(new LoadGameRequest());

            Assert.AreEqual(0, _requests.Count);
            CollectionAssert.AreEqual(new[] { "failed" }, _events);
        }

        [Test]
        public void SaveGame_SaveWasUnreadable_LeavesStoredSaveUnchanged()
        {
            _saveSlots.Storage.SaveText(SaveSlotKey, "{ not json");
            LogAssert.Expect(LogType.Warning, new Regex("cannot be read"));
            _context.Bus.Publish(new LoadGameRequest());

            _context.Bus.Publish(new SaveGameRequest());

            Assert.AreEqual("{ not json", _saveSlots.Storage.LoadText(SaveSlotKey));
        }

        [Test]
        public void LoadGame_SpawnThrows_LogsExceptionAndPublishesGameLoadFailed()
        {
            _throwOnSpawn = true;

            LogAssert.Expect(LogType.Exception, new Regex("spawn handler failure"));
            _context.Bus.Publish(new LoadGameRequest());

            CollectionAssert.AreEqual(new[] { "failed" }, _events);
        }

        [Test]
        public void LoadGame_SpawnFinishesLater_PublishesGameLoadedAfterSpawn()
        {
            _holdSpawns = true;

            _context.Bus.Publish(new LoadGameRequest());
            var eventsWhileSpawning = _events.Count;
            AnswerSpawn(_heldSpawns[0]);

            Assert.AreEqual(0, eventsWhileSpawning);
            CollectionAssert.AreEqual(new[] { "spawn", "loaded" }, _events);
        }

        [Test]
        public void LoadGame_TwoRoots_RequestsSecondSpawnAfterFirstFinishes()
        {
            var companion = _context.CreateObject<EntityDefinition>();
            companion.name = "Companion";
            _entityDefinitions.Register(companion);
            StoreSave(
                ("Companion_0", Record(companion.Id, OriginType.Root, _camp.Id, Vector2.zero)),
                ("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));
            _holdSpawns = true;

            _context.Bus.Publish(new LoadGameRequest());
            var requestsWhileFirstSpawns = _requests.Count;
            AnswerSpawn(_heldSpawns[0]);
            AnswerSpawn(_heldSpawns[1]);

            Assert.AreEqual(1, requestsWhileFirstSpawns);
            Assert.AreEqual(2, _requests.Count);
            CollectionAssert.AreEqual(new[] { "spawn", "spawn", "loaded" }, _events);
        }

        [Test]
        public void SaveGame_WhileRootSpawnIsPending_LeavesStoredSaveUnchanged()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));
            _holdSpawns = true;
            _context.Bus.Publish(new LoadGameRequest());

            _context.Bus.Publish(new SaveGameRequest());

            Assert.AreEqual(0, _saveSlots.Repository.Load<GameSave>(SaveSlotKey).SavedAtUtc);
        }

        [Test]
        public void SaveGame_RootDidNotSpawnAnywhere_LeavesStoredSaveUnchanged()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));
            _failingSpawnLocations.Add(_meadows);
            _failingSpawnLocations.Add(_camp);
            LogAssert.Expect(LogType.Warning, new Regex("did not spawn in location 'Meadows'"));
            LogAssert.Expect(LogType.Error, new Regex("did not spawn at the new game location 'Camp' either"));
            _context.Bus.Publish(new LoadGameRequest());

            _context.Bus.Publish(new SaveGameRequest());

            Assert.AreEqual(0, _saveSlots.Repository.Load<GameSave>(SaveSlotKey).SavedAtUtc);
        }

        [Test]
        public void SaveGame_SpawnThrew_LeavesStoredSaveUnchanged()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));
            _throwOnSpawn = true;
            LogAssert.Expect(LogType.Exception, new Regex("spawn handler failure"));
            _context.Bus.Publish(new LoadGameRequest());

            _context.Bus.Publish(new SaveGameRequest());

            Assert.AreEqual(0, _saveSlots.Repository.Load<GameSave>(SaveSlotKey).SavedAtUtc);
        }

        [Test]
        public void SaveGame_AfterGameLoaded_WritesSave()
        {
            StoreSave(("Player_0", Record(_hero.Id, OriginType.Root, _meadows.Id, new Vector2(3f, 4f))));
            _context.Bus.Publish(new LoadGameRequest());

            _context.Bus.Publish(new SaveGameRequest());

            Assert.Greater(_saveSlots.Repository.Load<GameSave>(SaveSlotKey).SavedAtUtc, 0);
        }

        private void AnswerSpawn(SpawnEntityRequest request)
        {
            if (_failingSpawnLocations.Contains(request.Placement.Location))
            {
                request.OnSpawnCompleted(null);
                return;
            }

            _events.Add("spawn");
            request.OnSpawnCompleted(Prepare(request));
        }

        private void StoreSave(params (string Key, EntitySave Save)[] records)
        {
            var entitySaves = new Dictionary<string, EntitySave>();
            foreach (var record in records)
            {
                entitySaves[record.Key] = record.Save;
            }
            _saveSlots.Repository.Save(SaveSlotKey, new GameSave
            {
                EntitySaves = entitySaves,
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
            entity.AddModule(new PersistenceModule());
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
