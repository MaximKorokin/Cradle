using Assets._Game.Scripts.Infrastructure.Persistence;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Infrastructure.Persistence
{
    public sealed class SaveSlotServiceTests
    {
        private SaveSlotTestContext _context;

        [SetUp]
        public void SetUp()
        {
            _context = new SaveSlotTestContext(3);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void Constructor_NoSaves_FirstSaveSlotIsActiveAndAllAreEmpty()
        {
            var service = _context.CreateSaveSlotService();

            var saveSlots = service.GetSaveSlots();

            Assert.AreEqual("Save_0", service.ActiveSaveSlotKey);
            CollectionAssert.AreEqual(new[] { "Save_0", "Save_1", "Save_2" }, new[] { saveSlots[0].Key, saveSlots[1].Key, saveSlots[2].Key });
            CollectionAssert.AreEqual(new[] { 1, 2, 3 }, new[] { saveSlots[0].Number, saveSlots[1].Number, saveSlots[2].Number });
            Assert.IsFalse(saveSlots[0].IsUsed || saveSlots[1].IsUsed || saveSlots[2].IsUsed);
        }

        [Test]
        public void SaveActiveGameSave_SelectedSaveSlot_WritesOnlyThatSaveSlotWithItsTime()
        {
            var service = _context.CreateSaveSlotService();
            service.SelectSaveSlot("Save_1");

            service.SaveActiveGameSave(CreateGameSave(42));

            var saveSlots = service.GetSaveSlots();
            Assert.IsFalse(saveSlots[0].IsUsed);
            Assert.IsTrue(saveSlots[1].IsUsed);
            Assert.AreEqual(42, saveSlots[1].SavedAtUtc);
            Assert.AreEqual(42, _context.Repository.Load<GameSave>("Save_1").SavedAtUtc);
        }

        [Test]
        public void GetSaveSlots_SavedByEarlierService_ReturnsItsTime()
        {
            _context.CreateSaveSlotService().SaveActiveGameSave(CreateGameSave(42));

            var saveSlots = _context.CreateSaveSlotService().GetSaveSlots();

            Assert.IsTrue(saveSlots[0].IsUsed);
            Assert.AreEqual(42, saveSlots[0].SavedAtUtc);
        }

        [Test]
        public void GetSaveSlots_GameSaveStoredUnderSaveSlotKey_ReturnsItsTime()
        {
            _context.Repository.Save("Save_2", CreateGameSave(42));

            var saveSlots = _context.CreateSaveSlotService().GetSaveSlots();

            Assert.IsTrue(saveSlots[2].IsUsed);
            Assert.AreEqual(42, saveSlots[2].SavedAtUtc);
        }

        [Test]
        public void GetSaveSlots_UnreadableGameSave_DeletesItAndReportsEmptySlot()
        {
            _context.Storage.SaveText("Save_1", "{ not json");
            var service = _context.CreateSaveSlotService();

            LogAssert.Expect(LogType.Warning, new Regex("save slot 'Save_1' cannot be read"));
            var saveSlots = service.GetSaveSlots();

            Assert.IsFalse(saveSlots[1].IsUsed);
            Assert.IsNull(_context.Repository.Load<GameSave>("Save_1"));
        }

        [Test]
        public void LoadActiveGameSave_UnreadableGameSave_DeletesItAndReturnsNull()
        {
            _context.Storage.SaveText("Save_1", "{ not json");
            var service = _context.CreateSaveSlotService();
            service.SelectSaveSlot("Save_1");

            LogAssert.Expect(LogType.Warning, new Regex("save slot 'Save_1' cannot be read"));
            var gameSave = service.LoadActiveGameSave();

            Assert.IsNull(gameSave);
            Assert.IsNull(_context.Repository.Load<GameSave>("Save_1"));
        }

        [Test]
        public void LoadActiveGameSave_SelectedSaveSlot_ReturnsItsGameSave()
        {
            _context.Repository.Save("Save_2", CreateGameSave(42));
            var service = _context.CreateSaveSlotService();
            service.SelectSaveSlot("Save_2");

            var gameSave = service.LoadActiveGameSave();

            Assert.AreEqual(42, gameSave.SavedAtUtc);
        }

        [Test]
        public void DeleteSaveSlot_UsedSaveSlot_RemovesGameSaveAndRaisesChanged()
        {
            var service = _context.CreateSaveSlotService();
            service.SaveActiveGameSave(CreateGameSave(42));
            var changedCount = 0;
            service.SaveSlotsChanged += () => changedCount++;

            service.DeleteSaveSlot("Save_0");

            Assert.IsFalse(service.GetSaveSlots()[0].IsUsed);
            Assert.IsNull(_context.Repository.Load<GameSave>("Save_0"));
            Assert.AreEqual(1, changedCount);
        }

        [Test]
        public void TryGetMostRecentSaveSlot_NoSaves_ReturnsFalse()
        {
            var service = _context.CreateSaveSlotService();

            Assert.IsFalse(service.TryGetMostRecentSaveSlot(out _));
        }

        [Test]
        public void TryGetMostRecentSaveSlot_SeveralSaves_ReturnsLatest()
        {
            var service = _context.CreateSaveSlotService();
            service.SaveActiveGameSave(CreateGameSave(10));
            service.SelectSaveSlot("Save_1");
            service.SaveActiveGameSave(CreateGameSave(30));
            service.SelectSaveSlot("Save_2");
            service.SaveActiveGameSave(CreateGameSave(20));

            Assert.IsTrue(service.TryGetMostRecentSaveSlot(out var saveSlotKey));
            Assert.AreEqual("Save_1", saveSlotKey);
        }

        [Test]
        public void SelectSaveSlot_UnknownKey_Throws()
        {
            var service = _context.CreateSaveSlotService();

            Assert.Throws<ArgumentException>(() => service.SelectSaveSlot("Save_3"));
            Assert.AreEqual("Save_0", service.ActiveSaveSlotKey);
        }

        private static GameSave CreateGameSave(long savedAtUtc)
        {
            return new GameSave
            {
                Version = 1,
                SavedAtUtc = savedAtUtc,
                EntitySaves = new Dictionary<string, EntitySave>(),
            };
        }
    }
}
