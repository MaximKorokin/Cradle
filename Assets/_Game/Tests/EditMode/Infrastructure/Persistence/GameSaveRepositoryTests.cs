using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Persistence.DataTypes;
using Assets._Game.Scripts.UI.Windows;
using NUnit.Framework;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Infrastructure.Persistence
{
    public sealed class GameSaveRepositoryTests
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
        public void Load_MissingKey_ReturnsNull()
        {
            Assert.IsNull(_repository.Load("missing"));
        }

        [Test]
        public void Load_AfterSavingNull_ReturnsNull()
        {
            _repository.Save("slot", null);

            Assert.IsNull(_repository.Load("slot"));
        }

        [Test]
        public void SaveAndLoad_FullSave_RoundTrips()
        {
            var save = new GameSave
            {
                Version = 1,
                SavedAtUtc = 638000000000000000L,
                EntitySaves = new Dictionary<string, EntitySave>
                {
                    ["player"] = new EntitySave
                    {
                        DefinitionId = "hero",
                        InventorySave = new InventorySave
                        {
                            Items = new[]
                            {
                                new InventorySlotSave
                                {
                                    Slot = 3,
                                    Stack = new ItemStackSave
                                    {
                                        ItemDefinitionId = "sword",
                                        Amount = 1,
                                        InstanceData = new[] { new EncodedSaveData { Type = "Enchant", Json = "2" } }
                                    }
                                }
                            }
                        },
                        HealthSave = new HealthSave { CurrentHealth = 12.5f, IsDead = false },
                        LevelingSave = new LevelingSave { Level = 4, Experience = 5000000000L },
                        LocationSave = new LocationSave { LocationId = "forest", Position = new SerializableVector2(1.5f, -2f) }
                    }
                },
                WindowSaves = new Dictionary<WindowId, WindowSave>
                {
                    [WindowId.Stats] = new WindowSave { WindowId = WindowId.Stats, Position = new SerializableVector2(10f, 20f) }
                }
            };

            _repository.Save("slot", save);
            var loaded = _repository.Load("slot");

            Assert.AreEqual(1, loaded.Version);
            Assert.AreEqual(save.SavedAtUtc, loaded.SavedAtUtc);
            var player = loaded.EntitySaves["player"];
            Assert.AreEqual("hero", player.DefinitionId);
            var slot = player.InventorySave.Items[0];
            Assert.AreEqual(3, slot.Slot);
            Assert.AreEqual("sword", slot.Stack.ItemDefinitionId);
            Assert.AreEqual("Enchant", slot.Stack.InstanceData[0].Type);
            Assert.AreEqual("2", slot.Stack.InstanceData[0].Json);
            Assert.AreEqual(12.5f, player.HealthSave.CurrentHealth);
            Assert.AreEqual(5000000000L, player.LevelingSave.Experience);
            Assert.AreEqual(1.5f, player.LocationSave.Position.X);
            Assert.AreEqual(-2f, player.LocationSave.Position.Y);
            Assert.IsNull(player.EquipmentSave);
            Assert.AreEqual(20f, loaded.WindowSaves[WindowId.Stats].Position.Y);
        }

        [Test]
        public void Load_InstanceDataStoredAsSingleObject_ReadsAsOneElementArray()
        {
            _storage.SaveText("slot", "{\"EntitySaves\":{\"p\":{\"InventorySave\":{\"Items\":[{\"Slot\":0,\"Stack\":{\"ItemDefinitionId\":\"a\",\"Amount\":2,\"InstanceData\":{\"Type\":\"Enchant\",\"Json\":\"1\"}}}]}}}}");

            var stack = _repository.Load("slot").EntitySaves["p"].InventorySave.Items[0].Stack;

            Assert.AreEqual(1, stack.InstanceData.Length);
            Assert.AreEqual("Enchant", stack.InstanceData[0].Type);
        }

        [Test]
        public void Load_InstanceDataNull_KeepsNull()
        {
            _storage.SaveText("slot", "{\"EntitySaves\":{\"p\":{\"InventorySave\":{\"Items\":[{\"Slot\":0,\"Stack\":{\"ItemDefinitionId\":\"a\",\"Amount\":2,\"InstanceData\":null}}]}}}}");

            var stack = _repository.Load("slot").EntitySaves["p"].InventorySave.Items[0].Stack;

            Assert.IsNull(stack.InstanceData);
        }
    }

    /// <summary>
    /// Storage that keeps saves in memory and, like PlayerPrefs, returns an empty string for a missing key.
    /// </summary>
    public sealed class InMemorySaveStorage : ISaveStorage
    {
        private readonly Dictionary<string, string> _values = new();

        public string LoadText(string key) => _values.TryGetValue(key, out var value) ? value : "";

        public void SaveText(string key, string value) => _values[key] = value;
    }
}
