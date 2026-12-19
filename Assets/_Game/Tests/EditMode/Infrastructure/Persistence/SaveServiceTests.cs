using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Persistence;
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
        private const string FirstSaveSlot = "Save_0";

        private readonly List<EntityDefinition> _definitions = new();
        private SaveSlotTestContext _context;
        private SaveRepository _repository;
        private SaveSlotService _saveSlotService;

        [SetUp]
        public void SetUp()
        {
            _context = new SaveSlotTestContext(2);
            _repository = _context.Repository;
            _saveSlotService = _context.CreateSaveSlotService();
        }

        [TearDown]
        public void TearDown()
        {
            for (int i = 0; i < _definitions.Count; i++)
            {
                UnityEngine.Object.DestroyImmediate(_definitions[i]);
            }
            _definitions.Clear();
            _context.Dispose();
        }

        [Test]
        public void LoadGameSave_NoSave_StartsEmptySave()
        {
            var service = CreateService();

            service.TryLoadGameSave();
            service.FlushGameSave();

            var saved = _repository.Load<GameSave>(FirstSaveSlot);
            Assert.IsNotNull(saved.EntitySaves);
            Assert.AreEqual(0, saved.EntitySaves.Count);
        }

        [Test]
        public void FlushGameSave_SecondSaveSlotSelected_WritesLoadedEntitiesOnlyToIt()
        {
            StoreSave("Save_1");
            _saveSlotService.SelectSaveSlot("Save_1");
            var service = CreateService();

            service.TryLoadGameSave();
            service.FlushGameSave();

            Assert.IsTrue(_repository.Load<GameSave>("Save_1").EntitySaves.ContainsKey("player"));
            Assert.IsNull(_repository.Load<GameSave>(FirstSaveSlot));
        }

        [Test]
        public void FlushGameSave_SetsVersionTimestampAndSaveSlotTime()
        {
            StoreSave(FirstSaveSlot, 0, 0);
            var service = CreateService();
            service.TryLoadGameSave();
            var before = DateTime.UtcNow.Ticks;

            service.FlushGameSave();

            var saved = _repository.Load<GameSave>(FirstSaveSlot);
            Assert.AreEqual(1, saved.Version);
            Assert.GreaterOrEqual(saved.SavedAtUtc, before);
            Assert.AreEqual(saved.SavedAtUtc, _saveSlotService.GetSaveSlots()[0].SavedAtUtc);
        }

        [Test]
        public void GetRootEntitySaves_RootAndSpotRecords_ReturnsOnlyRoots()
        {
            _repository.Save(FirstSaveSlot, new GameSave
            {
                EntitySaves = new Dictionary<string, EntitySave>
                {
                    ["player"] = new EntitySave { DefinitionId = "hero", OriginSave = new OriginSave { OriginId = "", OriginType = OriginType.Root } },
                    ["camp/spot-1/chest/0"] = new EntitySave { DefinitionId = "chest", OriginSave = new OriginSave { OriginId = "spot-1", OriginType = OriginType.SpawnSpot } },
                    ["legacy"] = new EntitySave { DefinitionId = "crate" },
                },
            });
            var service = CreateService();
            service.TryLoadGameSave();

            var roots = service.GetRootEntitySaves();

            Assert.AreEqual(1, roots.Count);
            Assert.AreEqual("player", roots[0].Key);
            Assert.AreEqual("hero", roots[0].Value.DefinitionId);
        }

        [Test]
        public void SaveEntity_PersistentEntityWithoutKey_LogsErrorAndSavesNothing()
        {
            var service = CreateService();
            service.TryLoadGameSave();
            var entity = CreateEntity("Chest", true);

            LogAssert.Expect(LogType.Error, new Regex("'Chest' has no persistence key"));
            service.SaveEntity(entity);
            service.FlushGameSave();

            Assert.AreEqual(0, _repository.Load<GameSave>(FirstSaveSlot).EntitySaves.Count);
        }

        [Test]
        public void LoadEntity_PersistentEntityWithoutKey_LogsError()
        {
            var service = CreateService();
            service.TryLoadGameSave();
            var entity = CreateEntity("Chest", true);

            LogAssert.Expect(LogType.Error, new Regex("'Chest' has no persistence key"));
            service.LoadEntity(entity);
        }

        [Test]
        public void SaveEntity_EntityWithoutPersistenceModule_LogsWarningAndSavesNothing()
        {
            var service = CreateService();
            service.TryLoadGameSave();
            var entity = CreateEntity("Rock", false);

            LogAssert.Expect(LogType.Warning, new Regex("'Rock' has no persistence module"));
            service.SaveEntity(entity);
            service.FlushGameSave();

            Assert.AreEqual(0, _repository.Load<GameSave>(FirstSaveSlot).EntitySaves.Count);
        }

        [Test]
        public void LoadEntity_EntityWithoutPersistenceModule_LogsWarning()
        {
            var service = CreateService();
            service.TryLoadGameSave();
            var entity = CreateEntity("Rock", false);

            LogAssert.Expect(LogType.Warning, new Regex("'Rock' has no persistence module"));
            service.LoadEntity(entity);
        }

        private void StoreSave(string saveSlotKey, int version = 1, long savedAtUtc = 1)
        {
            _repository.Save(saveSlotKey, new GameSave
            {
                Version = version,
                SavedAtUtc = savedAtUtc,
                EntitySaves = new Dictionary<string, EntitySave> { ["player"] = new EntitySave { DefinitionId = "hero" } },
            });
        }

        private SaveService CreateService()
        {
            return new SaveService(_saveSlotService, null);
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
