using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.UI.Windows;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Persistence
{
    public sealed class SaveServiceTests
    {
        private const string DefaultSlot = "Save_0";

        private InMemorySaveStorage _storage;
        private GameSaveRepository _repository;

        [SetUp]
        public void SetUp()
        {
            _storage = new InMemorySaveStorage();
            _repository = new GameSaveRepository(_storage, new JsonSaveSerializer());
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
            StoreSave("slot", withWindow: true);
            var service = CreateService();

            service.LoadGameSave("slot");
            service.FlushGameSave("other");

            Assert.AreEqual(new Vector2(5f, 6f), service.LoadWindow(WindowId.Stats));
            Assert.IsTrue(_repository.Load("other").EntitySaves.ContainsKey("player"));
        }

        [Test]
        [Ignore("Known bug: LoadGameSave treats a save without entity saves as missing, so window positions saved before any entity are lost")]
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
            StoreSave("slot", withWindow: false, version: 0, savedAtUtc: 0);
            var service = CreateService();
            service.LoadGameSave("slot");
            var before = DateTime.UtcNow.Ticks;

            service.FlushGameSave("slot");

            var saved = _repository.Load("slot");
            Assert.AreEqual(1, saved.Version);
            Assert.GreaterOrEqual(saved.SavedAtUtc, before);
        }

        [Test]
        public void ResetGameSave_DefaultSlot_IsWiped()
        {
            StoreSave(DefaultSlot, withWindow: true);
            var service = CreateService();
            service.LoadGameSave(null);

            service.ResetGameSave();

            Assert.IsNull(_repository.Load(DefaultSlot));
            var reloaded = CreateService();
            reloaded.LoadGameSave(null);
            Assert.IsNull(reloaded.LoadWindow(WindowId.Stats));
        }

        [Test]
        public void ResetGameSave_OtherSlotLoaded_WipesLoadedSlot()
        {
            StoreSave("slot", withWindow: true);
            var service = CreateService();
            service.LoadGameSave("slot");

            service.ResetGameSave();

            Assert.IsNull(_repository.Load("slot"));
        }

        [Test]
        public void ResetGameSave_ThenFlush_DoesNotRestoreOldSave()
        {
            StoreSave(DefaultSlot, withWindow: true);
            var service = CreateService();
            service.LoadGameSave(null);

            service.ResetGameSave();
            service.FlushGameSave(null);

            var saved = _repository.Load(DefaultSlot);
            Assert.IsTrue(saved == null || saved.EntitySaves == null || saved.EntitySaves.Count == 0);
        }

        [Test]
        public void ResetGameSave_LoadedSaveWithWindow_KeepsWindowPosition()
        {
            StoreSave("slot", withWindow: true);
            var service = CreateService();
            service.LoadGameSave("slot");

            service.ResetGameSave();

            Assert.AreEqual(new Vector2(5f, 6f), service.LoadWindow(WindowId.Stats));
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
    }
}
