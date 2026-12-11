using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Infrastructure.Calculators;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.ItemSets;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class InventorySystemTests
    {
        private const float Tolerance = 0.0001f;

        private readonly List<Object> _createdObjects = new();

        private ItemTestContext _items;
        private GlobalEventBus _bus;
        private StatSystem _statSystem;
        private InventorySystem _inventorySystem;
        private StatModule _stats;
        private InventoryModel _inventory;
        private ItemDefinition _potion;
        private ItemDefinition _arrow;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestContext();
            _potion = CreateItem("Potion", 1);
            _arrow = CreateItem("Arrow", 2);
            _inventory = _items.CreateInventory(4);

            var statsConfig = CreateObject<StatsConfig>();
            ItemTestContext.SetAutoProperty(statsConfig, nameof(StatsConfig.TickRate), 1f);
            var entities = new EntityRepository();
            _bus = new GlobalEventBus();
            _statSystem = new StatSystem(_bus, entities, new DerivedStatsCalculator(), statsConfig, CreateObject<LevelingConfig>(), new ItemSetDefinitionCatalog());
            _inventorySystem = new InventorySystem(_bus, entities);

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
            foreach (var module in entity.Modules)
            {
                module.Initialize();
            }

            entities.Add(entity);
            entity.MarkCreated();

            _inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_potion, 3));
            _inventory.AddToSlot(new InventorySlot(3), ItemTestContext.CreateSnapshot(_arrow, 7));
        }

        [TearDown]
        public void TearDown()
        {
            _inventorySystem.Dispose();
            _statSystem.Dispose();
            _items.Dispose();
            foreach (var createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void SortRequest_StacksMove_CarryWeightNeverCountsStackTwice()
        {
            var seenWeights = new List<float>();
            _stats.Stats.StatChanged += id =>
            {
                if (id == StatId.CarryWeight)
                {
                    seenWeights.Add(_stats.Stats.Get(StatId.CarryWeight));
                }
            };

            _bus.Publish(new InventorySortRequest(InventorySortingType.ByName, _inventory));

            // Overweight checks react to every CarryWeight change, so no intermediate value may exceed the real one
            Assert.AreEqual(17f, _stats.Stats.Get(StatId.CarryWeight), Tolerance);
            foreach (var weight in seenWeights)
            {
                Assert.AreEqual(17f, weight, Tolerance);
            }
        }

        [Test]
        public void SortRequest_ThenRemoveMovedStack_CarryWeightKeepsOnlyTheRest()
        {
            _bus.Publish(new InventorySortRequest(InventorySortingType.ByName, _inventory));

            _inventory.RemoveFromSlot(new InventorySlot(0), 7);

            Assert.AreEqual(3f, _stats.Stats.Get(StatId.CarryWeight), Tolerance);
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
