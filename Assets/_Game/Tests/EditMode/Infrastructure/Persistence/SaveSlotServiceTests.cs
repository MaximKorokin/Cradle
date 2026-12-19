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
            CollectionAssert.AreEqual(new[] { SaveSlotState.Empty, SaveSlotState.Empty, SaveSlotState.Empty }, new[] { saveSlots[0].State, saveSlots[1].State, saveSlots[2].State });
        }

        [Test]
        public void SaveActiveGameSave_SelectedSaveSlot_WritesOnlyThatSaveSlotWithItsTime()
        {
            var service = _context.CreateSaveSlotService();
            service.SelectSaveSlot("Save_1");

            service.SaveActiveGameSave(CreateGameSave(42));

            var saveSlots = service.GetSaveSlots();
            Assert.AreEqual(SaveSlotState.Empty, saveSlots[0].State);
            Assert.AreEqual(SaveSlotState.Used, saveSlots[1].State);
            Assert.AreEqual(42, saveSlots[1].SavedAtUtc);
            Assert.AreEqual(42, _context.Repository.Load<GameSave>("Save_1").SavedAtUtc);
        }

        [Test]
        public void GetSaveSlots_SavedByEarlierService_ReturnsItsTime()
        {
            _context.CreateSaveSlotService().SaveActiveGameSave(CreateGameSave(42));

            var saveSlots = _context.CreateSaveSlotService().GetSaveSlots();

            Assert.AreEqual(SaveSlotState.Used, saveSlots[0].State);
            Assert.AreEqual(42, saveSlots[0].SavedAtUtc);
        }

        [Test]
        public void GetSaveSlots_GameSaveStoredUnderSaveSlotKey_ReturnsItsTime()
        {
            _context.Repository.Save("Save_2", CreateGameSave(42));

            var saveSlots = _context.CreateSaveSlotService().GetSaveSlots();

            Assert.AreEqual(SaveSlotState.Used, saveSlots[2].State);
            Assert.AreEqual(42, saveSlots[2].SavedAtUtc);
        }

        [Test]
        public void GetSaveSlots_UnreadableGameSave_ReportsDamagedSaveSlotAndKeepsIt()
        {
            _context.Storage.SaveText("Save_1", "{ not json");
            var service = _context.CreateSaveSlotService();

            LogAssert.Expect(LogType.Warning, new Regex("save slot 'Save_1' cannot be read"));
            var saveSlots = service.GetSaveSlots();

            Assert.AreEqual(SaveSlotState.Damaged, saveSlots[1].State);
            Assert.AreEqual("{ not json", _context.Storage.LoadText("Save_1"));
        }

        [Test]
        public void TryLoadActiveGameSave_UnreadableGameSave_ReturnsFalseAndKeepsIt()
        {
            _context.Storage.SaveText("Save_1", "{ not json");
            var service = _context.CreateSaveSlotService();
            service.SelectSaveSlot("Save_1");

            LogAssert.Expect(LogType.Warning, new Regex("save slot 'Save_1' cannot be read"));
            var isLoaded = service.TryLoadActiveGameSave(out var gameSave);

            Assert.IsFalse(isLoaded);
            Assert.IsNull(gameSave);
            Assert.AreEqual("{ not json", _context.Storage.LoadText("Save_1"));
        }

        [Test]
        public void TryLoadActiveGameSave_EmptySaveSlot_ReturnsTrueWithoutGameSave()
        {
            var service = _context.CreateSaveSlotService();

            var isLoaded = service.TryLoadActiveGameSave(out var gameSave);

            Assert.IsTrue(isLoaded);
            Assert.IsNull(gameSave);
        }

        [Test]
        public void TryLoadActiveGameSave_SelectedSaveSlot_ReturnsItsGameSave()
        {
            _context.Repository.Save("Save_2", CreateGameSave(42));
            var service = _context.CreateSaveSlotService();
            service.SelectSaveSlot("Save_2");

            var isLoaded = service.TryLoadActiveGameSave(out var gameSave);

            Assert.IsTrue(isLoaded);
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

            Assert.AreEqual(SaveSlotState.Empty, service.GetSaveSlots()[0].State);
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
        public void TryGetMostRecentSaveSlot_OnlyDamagedSave_ReturnsFalse()
        {
            _context.Storage.SaveText("Save_1", "{ not json");
            var service = _context.CreateSaveSlotService();

            LogAssert.Expect(LogType.Warning, new Regex("save slot 'Save_1' cannot be read"));
            Assert.IsFalse(service.TryGetMostRecentSaveSlot(out _));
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
