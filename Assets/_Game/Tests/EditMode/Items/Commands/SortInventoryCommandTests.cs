using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Infrastructure.Calculators;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.ItemSets;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Items.Commands
{
    public sealed class SortInventoryCommandTests
    {
        private const float Tolerance = 0.0001f;

        private readonly List<Object> _createdObjects = new();

        private ItemTestContext _items;
        private GlobalEventBus _bus;
        private StatSystem _statSystem;
        private ItemCommandHandler _handler;
        private ItemContainerPath _inventoryPath;
        private ItemContainerPath _storagePath;
        private StatModule _stats;
        private InventoryModel _inventory;
        private InventoryModel _storage;
        private ItemDefinition _potion;
        private ItemDefinition _arrow;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestContext();
            _potion = CreateItem("Potion", 1);
            _arrow = CreateItem("Arrow", 2);
            _inventory = _items.CreateInventory(4);
            _storage = _items.CreateInventory(4);

            var statsConfig = CreateObject<StatsConfig>();
            ItemTestContext.SetAutoProperty(statsConfig, nameof(StatsConfig.TickRate), 1f);
            var entities = new EntityRepository();
            _bus = new GlobalEventBus();
            _statSystem = new StatSystem(_bus, entities, new DerivedStatsCalculator(), statsConfig, CreateObject<LevelingConfig>(), new ItemSetDefinitionCatalog());
            _handler = new ItemCommandHandler(_bus, entities, _items.Catalog, new ItemContainerResolver(entities), CreateObject<ItemsConfig>());

            var entity = new Entity(null);
            _stats = new StatModule(new StatsController(new[]
            {
                (StatId.HpMax, 100f),
                (StatId.CarryWeight, 0f),
                (StatId.SizeScale, 1f),
                (StatId.Strength, 0f),
                (StatId.Agility, 0f),
                (StatId.PhysicalRangeMultiplier, 1f),
                (StatId.PhysicalAttack, 0f),
                (StatId.PhysicalAttackSpeed, 1f),
            }, new StatRegulator()));
            entity.AddModule(new RestrictionStateModule());
            entity.AddModule(_stats);
            entity.AddModule(new HealthModule());
            entity.AddModule(new InventoryModule(_inventory));
            entity.AddModule(new StorageModule(_storage));
            foreach (var module in entity.Modules)
            {
                module.Initialize();
            }

            entities.Add(entity);
            entity.MarkCreated();
            _inventoryPath = ItemContainerPath.Inventory(entity.Id);
            _storagePath = ItemContainerPath.Storage(entity.Id);

            _inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_potion, 3));
            _inventory.AddToSlot(new InventorySlot(3), ItemTestContext.CreateSnapshot(_arrow, 7));
        }

        [TearDown]
        public void TearDown()
        {
            _statSystem.Dispose();
            _items.Dispose();
            foreach (var createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void Handle_SortMovesStacks_CarryWeightStaysTheSame()
        {
            var seenWeights = new List<float>();
            _stats.Stats.StatChanged += id =>
            {
                if (id == StatId.CarryWeight)
                {
                    seenWeights.Add(_stats.Stats.Get(StatId.CarryWeight));
                }
            };

            _handler.Handle(new SortInventoryCommand(_inventoryPath, InventorySortingType.ByName));

            Assert.AreEqual(17f, _stats.Stats.Get(StatId.CarryWeight), Tolerance);
            foreach (var weight in seenWeights)
            {
                Assert.AreEqual(17f, weight, Tolerance);
            }
        }

        [Test]
        public void Handle_SortThenRemoveMovedStack_CarryWeightKeepsOnlyTheRest()
        {
            _handler.Handle(new SortInventoryCommand(_inventoryPath, InventorySortingType.ByName));

            _inventory.RemoveFromSlot(new InventorySlot(0), 7);

            Assert.AreEqual(3f, _stats.Stats.Get(StatId.CarryWeight), Tolerance);
        }

        [Test]
        public void Handle_ByPurpose_PutsWeaponBeforeResources()
        {
            var sword = _items.CreateEquipment("Sword", EquipmentSlotType.Weapon);
            _inventory.AddToSlot(new InventorySlot(2), ItemTestContext.CreateSnapshot(sword, 1));

            _handler.Handle(new SortInventoryCommand(_inventoryPath, InventorySortingType.ByPurpose));

            Assert.AreEqual(sword, _inventory.Get(new InventorySlot(0))?.Definition);
        }

        [Test]
        public void Handle_StoragePath_SortsStorage()
        {
            _storage.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 3));
            _storage.AddToSlot(new InventorySlot(3), ItemTestContext.CreateSnapshot(_arrow, 7));

            var result = _handler.Handle(new SortInventoryCommand(_storagePath, InventorySortingType.ByName));

            Assert.IsTrue(result);
            Assert.AreEqual(_arrow, _storage.Get(new InventorySlot(0))?.Definition);
            Assert.AreEqual(_potion, _storage.Get(new InventorySlot(1))?.Definition);
        }

        [Test]
        public void Handle_ContainerNotFound_ReturnsFalse()
        {
            var result = _handler.Handle(new SortInventoryCommand(ItemContainerPath.Inventory("missing"), InventorySortingType.ByName));

            Assert.IsFalse(result);
        }

        private ItemDefinition CreateItem(string name, int weight)
        {
            var definition = _items.CreateItem(name, 10);
            ItemTestContext.SetAutoProperty(definition, nameof(ItemDefinition.Weight), weight);
            return definition;
        }

        private T CreateObject<T>() where T : ScriptableObject
        {
            var createdObject = ScriptableObject.CreateInstance<T>();
            _createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
