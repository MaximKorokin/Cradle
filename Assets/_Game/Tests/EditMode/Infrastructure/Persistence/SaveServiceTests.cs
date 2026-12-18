using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.UI.Windows;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Infrastructure.Persistence
{
    public sealed class SaveServiceTests
    {
        private const string DefaultSlot = "Save_0";

        private readonly List<EntityDefinition> _definitions = new();
        private InMemorySaveStorage _storage;
        private GameSaveRepository _repository;

        [SetUp]
        public void SetUp()
        {
            _storage = new InMemorySaveStorage();
            _repository = new GameSaveRepository(_storage, new JsonSaveSerializer());
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _definitions.Count; i++)
            {
                UnityEngine.Object.DestroyImmediate(_definitions[i]);
            }
            _definitions.Clear();
        }

        [Test]
        public void LoadWindow_BeforeLoadingSave_ReturnsNull()
        {
            var service = CreateService();

            Assert.IsNull(service.LoadWindow(WindowId.Stats));
        }

        [Test]
        public void LoadGameSave_NoSave_StartsEmptySave()
        {
            var service = CreateService();

            service.LoadGameSave("slot");
            service.FlushGameSave("slot");

            var saved = _repository.Load("slot");
            Assert.IsNotNull(saved.EntitySaves);
            Assert.AreEqual(0, saved.EntitySaves.Count);
            Assert.IsNotNull(saved.WindowSaves);
            Assert.AreEqual(0, saved.WindowSaves.Count);
        }

        [Test]
        public void LoadGameSave_StoredSaveWithEntities_RestoresEntitiesAndWindowPositions()
        {
            StoreSave("slot", true);
            var service = CreateService();

            service.LoadGameSave("slot");
            service.FlushGameSave("other");

            Assert.AreEqual(new Vector2(5f, 6f), service.LoadWindow(WindowId.Stats));
            Assert.IsTrue(_repository.Load("other").EntitySaves.ContainsKey("player"));
        }

        [Test]
        public void LoadGameSave_StoredSaveWithOnlyWindows_RestoresWindowPositions()
        {
            _repository.Save("slot", new GameSave
            {
                EntitySaves = new Dictionary<string, EntitySave>(),
                WindowSaves = new Dictionary<WindowId, WindowSave>
                {
                    [WindowId.Stats] = new WindowSave { WindowId = WindowId.Stats, Position = new Vector2(5f, 6f) }
                }
            });
            var service = CreateService();

            service.LoadGameSave("slot");

            Assert.AreEqual(new Vector2(5f, 6f), service.LoadWindow(WindowId.Stats));
        }

        [Test]
        public void SaveWindow_ThenLoadWindow_ReturnsPosition()
        {
            var service = CreateService();
            service.LoadGameSave("slot");

            service.SaveWindow(WindowId.Stats, new Vector2(3f, 4f));

            Assert.AreEqual(new Vector2(3f, 4f), service.LoadWindow(WindowId.Stats));
            Assert.IsNull(service.LoadWindow(WindowId.Equipment));
        }

        [Test]
        public void ResetWindowSaves_ForgetsPositions()
        {
            var service = CreateService();
            service.LoadGameSave("slot");
            service.SaveWindow(WindowId.Stats, new Vector2(3f, 4f));

            service.ResetWindowSaves();

            Assert.IsNull(service.LoadWindow(WindowId.Stats));
        }

        [Test]
        public void FlushGameSave_EmptyName_WritesDefaultSlot()
        {
            var service = CreateService();
            service.LoadGameSave(" ");

            service.FlushGameSave(null);

            Assert.IsNotNull(_repository.Load(DefaultSlot));
        }

        [Test]
        public void FlushGameSave_SetsVersionAndTimestamp()
        {
            StoreSave("slot", false, 0, 0);
            var service = CreateService();
            service.LoadGameSave("slot");
            var before = DateTime.UtcNow.Ticks;

            service.FlushGameSave("slot");

            var saved = _repository.Load("slot");
            Assert.AreEqual(1, saved.Version);
            Assert.GreaterOrEqual(saved.SavedAtUtc, before);
        }

        [Test]
        public void ResetGameSave_DefaultSlot_KeepsOnlyWindowsOnDisk()
        {
            StoreSave(DefaultSlot, true);
            var service = CreateService();
            service.LoadGameSave(null);

            service.ResetGameSave();

            Assert.AreEqual(0, _repository.Load(DefaultSlot).EntitySaves.Count);
            var reloaded = CreateService();
            reloaded.LoadGameSave(null);
            Assert.AreEqual(new Vector2(5f, 6f), reloaded.LoadWindow(WindowId.Stats));
        }

        [Test]
        public void ResetGameSave_OtherSlotLoaded_WipesLoadedSlot()
        {
            StoreSave("slot", true);
            var service = CreateService();
            service.LoadGameSave("slot");

            service.ResetGameSave();

            Assert.AreEqual(0, _repository.Load("slot").EntitySaves.Count);
        }

        [Test]
        public void ResetGameSave_ThenFlush_DoesNotRestoreOldSave()
        {
            StoreSave(DefaultSlot, true);
            var service = CreateService();
            service.LoadGameSave(null);

            service.ResetGameSave();
            service.FlushGameSave(null);

            var saved = _repository.Load(DefaultSlot);
            Assert.IsNotNull(saved);
            Assert.AreEqual(0, saved.EntitySaves.Count);
        }

        [Test]
        public void ResetGameSave_ThenFlushAndReload_KeepsWindowPositionWithoutProgress()
        {
            StoreSave("slot", true);
            var service = CreateService();
            service.LoadGameSave("slot");

            service.ResetGameSave();
            service.FlushGameSave("slot");

            var reloaded = CreateService();
            reloaded.LoadGameSave("slot");
            Assert.AreEqual(new Vector2(5f, 6f), reloaded.LoadWindow(WindowId.Stats));
            Assert.AreEqual(0, _repository.Load("slot").EntitySaves.Count);
        }

        [Test]
        public void GetRootEntitySaves_RootAndSpotRecords_ReturnsOnlyRoots()
        {
            _repository.Save("slot", new GameSave
            {
                EntitySaves = new Dictionary<string, EntitySave>
                {
                    ["player"] = new EntitySave { DefinitionId = "hero", OriginSave = new OriginSave { OriginId = "", OriginType = OriginType.Root } },
                    ["camp/spot-1/chest/0"] = new EntitySave { DefinitionId = "chest", OriginSave = new OriginSave { OriginId = "spot-1", OriginType = OriginType.SpawnSpot } },
                    ["legacy"] = new EntitySave { DefinitionId = "crate" },
                },
                WindowSaves = new Dictionary<WindowId, WindowSave>(),
            });
            var service = CreateService();
            service.LoadGameSave("slot");

            var roots = service.GetRootEntitySaves();

            Assert.AreEqual(1, roots.Count);
            Assert.AreEqual("player", roots[0].Key);
            Assert.AreEqual("hero", roots[0].Value.DefinitionId);
        }

        [Test]
        public void SaveEntity_PersistentEntityWithoutKey_LogsErrorAndSavesNothing()
        {
            var service = CreateService();
            service.LoadGameSave(DefaultSlot);
            var entity = CreateEntity("Chest", true);

            LogAssert.Expect(LogType.Error, new Regex("Cannot save entity .* of 'Chest': it has no persistence key"));
            service.SaveEntity(entity);
            service.FlushGameSave(DefaultSlot);

            Assert.AreEqual(0, _repository.Load(DefaultSlot).EntitySaves.Count);
        }

        [Test]
        public void LoadEntity_PersistentEntityWithoutKey_LogsError()
        {
            var service = CreateService();
            service.LoadGameSave(DefaultSlot);
            var entity = CreateEntity("Chest", true);

            LogAssert.Expect(LogType.Error, new Regex("Cannot load entity .* of 'Chest': it has no persistence key"));
            service.LoadEntity(entity);
        }

        [Test]
        public void SaveEntity_EntityWithoutPersistenceModule_LogsWarningAndSavesNothing()
        {
            var service = CreateService();
            service.LoadGameSave(DefaultSlot);
            var entity = CreateEntity("Rock", false);

            LogAssert.Expect(LogType.Warning, new Regex("Cannot save entity .* of 'Rock': it has no persistence module"));
            service.SaveEntity(entity);
            service.FlushGameSave(DefaultSlot);

            Assert.AreEqual(0, _repository.Load(DefaultSlot).EntitySaves.Count);
        }

        [Test]
        public void LoadEntity_EntityWithoutPersistenceModule_LogsWarning()
        {
            var service = CreateService();
            service.LoadGameSave(DefaultSlot);
            var entity = CreateEntity("Rock", false);

            LogAssert.Expect(LogType.Warning, new Regex("Cannot load entity .* of 'Rock': it has no persistence module"));
            service.LoadEntity(entity);
        }

        private void StoreSave(string slot, bool withWindow, int version = 1, long savedAtUtc = 1)
        {
            var windows = new Dictionary<WindowId, WindowSave>();
            if (withWindow)
            {
                windows[WindowId.Stats] = new WindowSave { WindowId = WindowId.Stats, Position = new Vector2(5f, 6f) };
            }

            _repository.Save(slot, new GameSave
            {
                Version = version,
                SavedAtUtc = savedAtUtc,
                EntitySaves = new Dictionary<string, EntitySave> { ["player"] = new EntitySave { DefinitionId = "hero" } },
                WindowSaves = windows
            });
        }

        private SaveService CreateService()
        {
            return new SaveService(_repository, null);
        }

        private Entity CreateEntity(string definitionName, bool withPersistenceModule)
        {
            var definition = ScriptableObject.CreateInstance<EntityDefinition>();
            definition.name = definitionName;
            _definitions.Add(definition);

            var entity = new Entity(definition);
            if (withPersistenceModule)
            {
                entity.AddModule(new PersistenceModule());
            }
            return entity;
        }
    }
}
