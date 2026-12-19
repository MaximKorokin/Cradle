using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Locations;
using Assets._Game.Tests.EditMode.Items;
using Assets._Game.Tests.EditMode.Locations;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class LootSystemTests
    {
        private ItemTestContext _items;
        private LootConfig _lootConfig;
        private DefaultEntityDefinitionReferences _references;
        private LocationTestContext _locations;
        private LocationInstance _meadows;
        private GlobalEventBus _bus;
        private EntityRepository _entities;
        private LootSystem _system;
        private ItemDefinition _scroll;
        private List<ItemCommandRequest> _itemCommands;
        private List<DespawnEntityRequest> _despawns;
        private List<SpawnEntityRequest> _spawns;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestContext();
            _lootConfig = ScriptableObject.CreateInstance<LootConfig>();
            _references = ScriptableObject.CreateInstance<DefaultEntityDefinitionReferences>();
            _locations = new LocationTestContext();
            _meadows = _locations.Load(_locations.CreateLocation("Meadows"));
            _bus = new GlobalEventBus();
            _entities = new EntityRepository();
            _system = new LootSystem(_bus, _entities, _lootConfig, _references, _locations.Service, _items.InstanceDataFactory);
            _scroll = _items.CreateItem("Scroll", 10);
            _itemCommands = new List<ItemCommandRequest>();
            _despawns = new List<DespawnEntityRequest>();
            _spawns = new List<SpawnEntityRequest>();
            _bus.Subscribe<ItemCommandRequest>(_itemCommands.Add);
            _bus.Subscribe<DespawnEntityRequest>(_despawns.Add);
            _bus.Subscribe<SpawnEntityRequest>(_spawns.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            _items.Dispose();
            Object.DestroyImmediate(_lootConfig);
            Object.DestroyImmediate(_references);
            _locations.Dispose();
        }

        [Test]
        public void PickupRequest_AllFits_AddsWholeLootAndDespawnsIt()
        {
            var picker = CreatePicker(2, out _);
            var loot = CreateLoot(_scroll, 4, new EmptyInstanceData(), out var lootItem);

            var result = RequestPickup(picker, loot);

            Assert.IsTrue(result);
            var command = SingleAddCommand();
            Assert.AreEqual(ItemContainerPath.Inventory(picker.Id), command.ToContainer);
            Assert.AreEqual(4, command.Item.Amount);
            Assert.AreEqual(0, lootItem.Amount);
            Assert.AreEqual(1, _despawns.Count);
            Assert.AreSame(loot, _despawns[0].Entity);
        }

        [Test]
        public void PickupRequest_PartFits_AddsWhatFitsAndKeepsRestOnGround()
        {
            var picker = CreatePicker(1, out var inventory);
            inventory.Add(ItemTestContext.CreateSnapshot(_scroll, 7));
            var loot = CreateLoot(_scroll, 5, new EmptyInstanceData(), out var lootItem);

            var result = RequestPickup(picker, loot);

            Assert.IsTrue(result);
            Assert.AreEqual(3, SingleAddCommand().Item.Amount);
            Assert.AreEqual(2, lootItem.Amount);
            Assert.AreEqual(0, _despawns.Count);
        }

        [Test]
        public void PickupRequest_NothingFits_ReportsFailureAndRequestsNothing()
        {
            var sword = _items.CreateItem("Sword", 1);
            var picker = CreatePicker(1, out var inventory);
            inventory.Add(ItemTestContext.CreateSnapshot(sword, 1));
            var loot = CreateLoot(_scroll, 1, new EmptyInstanceData(), out var lootItem);

            var result = RequestPickup(picker, loot);

            Assert.IsFalse(result);
            Assert.AreEqual(0, _itemCommands.Count);
            Assert.AreEqual(1, lootItem.Amount);
        }

        [Test]
        public void PickupRequest_LootWithInstanceData_AddsCopyOfData()
        {
            var sword = _items.CreateItem("Sword", 1);
            var picker = CreatePicker(1, out _);
            var instanceData = new EnchantInstanceData(3);
            var loot = CreateLoot(sword, 1, instanceData, out _);

            RequestPickup(picker, loot);

            var added = SingleAddCommand().Item.InstanceData;
            Assert.AreNotSame(instanceData, added);
            Assert.IsTrue(added.TryGet<EnchantInstanceData>(out var enchant));
            Assert.AreEqual(3, enchant.Level);
        }

        [Test]
        public void LootItemDropRequest_ItemWithoutInstanceData_SpawnsLootWithDefaultDataAtLocalPosition()
        {
            var potion = _items.CreateItem("Potion", 10, ItemTestContext.CreateUsableTrait(false, 5f));
            var source = new Entity(null);
            var location = new LocationModule();
            location.SetCurrentLocation(_meadows.Definition.Id);
            source.AddModule(location);

            _bus.Publish(new LootItemDropRequest(source, new Vector2(1003f, 4f), potion, 2));

            Assert.AreEqual(1, _spawns.Count);
            Assert.AreSame(_meadows.Definition, _spawns[0].Placement.Location);
            Assert.AreEqual(_meadows.ToLocal(new Vector2(1003f, 4f)), _spawns[0].Placement.LocalPosition);
            var lootEntity = new Entity(null);
            _spawns[0].PreInitializers[0].PreInitialize(lootEntity);
            Assert.IsTrue(lootEntity.GetModule<LootItemModule>().InstanceData.TryGet<CooldownInstanceData>(out _));
        }

        private bool RequestPickup(Entity picker, Entity loot)
        {
            var result = false;
            _bus.Publish(new LootPickupRequest(picker, loot, pickedUp => result = pickedUp));
            return result;
        }

        private AddItemCommand SingleAddCommand()
        {
            Assert.AreEqual(1, _itemCommands.Count);
            return (AddItemCommand)_itemCommands[0].Command;
        }

        private Entity CreatePicker(int inventoryCapacity, out InventoryModel inventory)
        {
            inventory = _items.CreateInventory(inventoryCapacity);
            var picker = new Entity(null);
            picker.AddModule(new InventoryModule(inventory));
            _entities.Add(picker);
            return picker;
        }

        private static Entity CreateLoot(ItemDefinition definition, int amount, IItemInstanceData instanceData, out LootItemModule lootItem)
        {
            lootItem = new LootItemModule(definition, amount, instanceData);
            var loot = new Entity(null);
            loot.AddModule(lootItem);
            return loot;
        }
    }
}
