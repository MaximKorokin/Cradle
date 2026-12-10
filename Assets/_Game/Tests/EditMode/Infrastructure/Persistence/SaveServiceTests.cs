using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.UI.Windows;
using NUnit.Framework;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Persistence
{
    public sealed class SaveServiceTests
    {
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

            Assert.IsNull(service.LoadWindow(WindowId.Stats));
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
        public void LoadGameSave_StoredSaveWithEntities_RestoresWindowPositions()
        {
            _repository.Save("slot", new GameSave
            {
                EntitySaves = new System.Collections.Generic.Dictionary<string, EntitySave> { ["player"] = new EntitySave() },
                WindowSaves = new System.Collections.Generic.Dictionary<WindowId, WindowSave>
                {
                    [WindowId.Stats] = new WindowSave { WindowId = WindowId.Stats, Position = new Vector2(5f, 6f) }
                }
            });
            var service = CreateService();

            service.LoadGameSave("slot");

            Assert.AreEqual(new Vector2(5f, 6f), service.LoadWindow(WindowId.Stats));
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

            Assert.IsNotNull(_repository.Load("Save_0"));
        }

        [Test]
        public void FlushGameSave_SetsVersionAndTimestamp()
        {
            var service = CreateService();
            service.LoadGameSave("slot");
            var before = System.DateTime.UtcNow.Ticks;

            service.FlushGameSave("slot");

            var saved = _repository.Load("slot");
            Assert.AreEqual(1, saved.Version);
            Assert.GreaterOrEqual(saved.SavedAtUtc, before);
        }

        [Test]
        public void ResetGameSave_ThenLoad_StartsEmptySave()
        {
            var service = CreateService();
            service.LoadGameSave(null);
            service.SaveWindow(WindowId.Stats, Vector2.one);
            service.FlushGameSave(null);

            service.ResetGameSave();
            var reloaded = CreateService();
            reloaded.LoadGameSave(null);

            Assert.IsNull(reloaded.LoadWindow(WindowId.Stats));
        }

        private SaveService CreateService()
        {
            return new SaveService(_repository, null);
        }
    }
}
