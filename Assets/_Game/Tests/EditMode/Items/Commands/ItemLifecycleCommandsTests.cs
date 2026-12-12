using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Infrastructure.Systems.GameAnalytics;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.Traits;
using NUnit.Framework;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Items.Commands
{
    public sealed class ItemLifecycleCommandsTests
    {
        private ItemCommandTestContext _context;
        private ItemDefinition _potion;
        private ItemDefinition _scroll;
        private ItemDefinition _sword;
        private ItemDefinition _soulGem;
        private List<LootItemDropRequest> _drops;
        private List<GameAnalyticsEvent> _analytics;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemCommandTestContext(2);
            _potion = _context.Items.CreateItem("Potion", 10, CreateUsableTrait(true, 10f));
            _scroll = _context.Items.CreateItem("Scroll", 10, CreateUsableTrait(false, 0f));
            _sword = _context.Items.CreateItem("Sword", 1);
            _soulGem = _context.Items.CreateItem(
                "Soul Gem",
                1,
                ItemTestContext.CreateRestrictionTrait(ItemRestrictions.Undestructible | ItemRestrictions.Undroppable));
            _drops = new List<LootItemDropRequest>();
            _analytics = new List<GameAnalyticsEvent>();
            _context.Bus.Subscribe<LootItemDropRequest>(_drops.Add);
            _context.Bus.Subscribe<GameAnalyticsEvent>(_analytics.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void Add_FreeSpace_AddsItem()
        {
            var result = _context.Handler.Handle(new AddItemCommand(_context.InventoryPath, _context.CreateStack(_sword, 1)));

            Assert.IsTrue(result);
            Assert.AreEqual(_sword, _context.Inventory.Get(new InventorySlot(0)).Value.Definition);
        }

        [Test]
        public void Add_MoreThanFits_AddsWhatFits()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_sword, 1));

            var result = _context.Handler.Handle(new AddItemCommand(_context.InventoryPath, _context.CreateStack(_scroll, 15)));

            Assert.IsTrue(result);
            Assert.AreEqual(10, _context.Inventory.Get(new InventorySlot(1)).Value.Amount);
            Assert.AreEqual(1, _analytics.Count);
            Assert.AreEqual(10f, _analytics[0].Value);
        }

        [Test]
        public void Add_FullInventory_ReportsFailure()
        {
            FillInventory();

            var result = _context.Handler.Handle(new AddItemCommand(_context.InventoryPath, _context.CreateStack(_sword, 1)));

            Assert.IsFalse(result);
            Assert.AreEqual(0, _analytics.Count);
        }

        [Test]
        public void DestroyFromSlot_PartOfStack_RemovesAmount()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_scroll, 5));

            var result = _context.Handler.Handle(new DestroyItemCommand(_context.InventoryPath, 0L, 2));

            Assert.IsTrue(result);
            Assert.AreEqual(3, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void DestroyById_SeveralStacks_RemovesFromAll()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_sword, 1));
            _context.Inventory.AddToSlot(new InventorySlot(1), _context.CreateStack(_sword, 1));

            var result = _context.Handler.Handle(new DestroyItemCommand(_context.InventoryPath, _sword.Id, 2));

            Assert.IsTrue(result);
            Assert.IsNull(_context.Inventory.Get(new InventorySlot(0)));
            Assert.IsNull(_context.Inventory.Get(new InventorySlot(1)));
        }

        [Test]
        public void DestroyById_UnknownItem_ReturnsFalse()
        {
            var result = _context.Handler.Handle(new DestroyItemCommand(_context.InventoryPath, "missing", 1));

            Assert.IsFalse(result);
        }

        [Test]
        public void DestroyFromSlot_EmptySlot_ReturnsFalse()
        {
            var result = _context.Handler.Handle(new DestroyItemCommand(_context.InventoryPath, 0L, 1));

            Assert.IsFalse(result);
        }

        [Test]
        public void DestroyFromSlot_UndestructibleItem_KeepsItem()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_soulGem, 1));

            var result = _context.Handler.Handle(new DestroyItemCommand(_context.InventoryPath, 0L, 1));

            Assert.IsFalse(result);
            ItemAssert.Stack(_context.Inventory.Get(new InventorySlot(0)), _soulGem, 1);
        }

        [Test]
        public void Drop_PartOfStack_RemovesAmountAndRequestsLoot()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_scroll, 5));

            var result = _context.Handler.Handle(new DropItemCommand(_context.InventoryPath, 0, 2));

            Assert.IsTrue(result);
            Assert.AreEqual(3, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(1, _drops.Count);
            Assert.AreEqual(_scroll, _drops[0].ItemDefinition);
            Assert.AreEqual(2, _drops[0].Amount);
        }

        [Test]
        public void Drop_EnchantedItem_KeepsInstanceData()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_sword, 1, new EnchantInstanceData(3)));

            _context.Handler.Handle(new DropItemCommand(_context.InventoryPath, 0, 1));

            Assert.IsTrue(_drops[0].InstanceData.TryGet<EnchantInstanceData>(out var enchant));
            Assert.AreEqual(3, enchant.Level);
        }

        [Test]
        public void Drop_PartOfEnchantedStack_LootKeepsOwnInstanceData()
        {
            var arrow = _context.Items.CreateItem("Arrow", 10);
            _context.Inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(arrow, 5, new EnchantInstanceData(3)));

            _context.Handler.Handle(new DropItemCommand(_context.InventoryPath, 0, 2));
            _context.Inventory.Get(new InventorySlot(0)).Value.InstanceData.TryGet<EnchantInstanceData>(out var remaining);
            remaining.Level = 5;

            Assert.IsTrue(_drops[0].InstanceData.TryGet<EnchantInstanceData>(out var dropped));
            Assert.AreEqual(3, dropped.Level);
        }

        [Test]
        public void Drop_MoreThanStack_DropsWholeStack()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_scroll, 3));

            _context.Handler.Handle(new DropItemCommand(_context.InventoryPath, 0, 10));

            Assert.IsNull(_context.Inventory.Get(new InventorySlot(0)));
            Assert.AreEqual(3, _drops[0].Amount);
        }

        [Test]
        public void Drop_UndroppableItem_KeepsItem()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_soulGem, 1));

            var result = _context.Handler.Handle(new DropItemCommand(_context.InventoryPath, 0, 1));

            Assert.IsFalse(result);
            ItemAssert.Stack(_context.Inventory.Get(new InventorySlot(0)), _soulGem, 1);
            Assert.AreEqual(0, _drops.Count);
        }

        [Test]
        public void Drop_EntityWithoutPosition_KeepsItem()
        {
            var inventory = _context.Items.CreateInventory(1);
            inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_scroll, 1));
            var chest = new Entity(null);
            chest.AddModule(new InventoryModule(inventory));
            _context.Entities.Add(chest);

            var result = _context.Handler.Handle(new DropItemCommand(ItemContainerPath.Inventory(chest.Id), 0, 1));

            Assert.IsFalse(result);
            ItemAssert.Stack(inventory.Get(new InventorySlot(0)), _scroll, 1);
        }

        [Test]
        public void Use_ConsumableItem_ConsumesOneAndStartsUse()
        {
            var uses = new List<ItemUseStartedEvent>();
            _context.Player.Subscribe<ItemUseStartedEvent>(uses.Add);
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 3));

            var result = _context.Handler.Handle(new UseItemCommand(_context.InventoryPath, 0, true));

            Assert.IsTrue(result);
            Assert.AreEqual(2, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(1, uses.Count);
        }

        [Test]
        public void Use_ConsumableInEquipment_ConsumesOneFromEquipmentSlot()
        {
            var bomb = _context.Items.CreateItem(
                "Bomb",
                5,
                ItemTestContext.CreateEquippableTrait(EquipmentSlotType.Utility),
                CreateUsableTrait(true, 0f));
            _context.Equipment.AddToSlot(ItemCommandTestContext.UtilitySlot, _context.CreateStack(bomb, 3));

            var result = _context.Handler.Handle(new UseItemCommand(_context.EquipmentPath, ItemCommandTestContext.UtilitySlot.ToInt64(), false));

            Assert.IsTrue(result);
            Assert.AreEqual(2, _context.Equipment.Get(ItemCommandTestContext.UtilitySlot).Value.Amount);
        }

        [Test]
        public void Use_NotConsumableItem_KeepsAmount()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_scroll, 3));

            var result = _context.Handler.Handle(new UseItemCommand(_context.InventoryPath, 0, true));

            Assert.IsTrue(result);
            Assert.AreEqual(3, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void Use_LastConsumable_EmptiesSlot()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 1));

            _context.Handler.Handle(new UseItemCommand(_context.InventoryPath, 0, true));

            Assert.IsNull(_context.Inventory.Get(new InventorySlot(0)));
        }

        [Test]
        public void Use_OnCooldown_ReturnsFalseAndKeepsItem()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 3));
            _context.Handler.Handle(new UseItemCommand(_context.InventoryPath, 0, true));

            var result = _context.Handler.Handle(new UseItemCommand(_context.InventoryPath, 0, true));

            Assert.IsFalse(result);
            Assert.AreEqual(2, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void Use_NotUsableItem_ReturnsFalse()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_sword, 1));

            var result = _context.Handler.Handle(new UseItemCommand(_context.InventoryPath, 0, true));

            Assert.IsFalse(result);
        }

        [Test]
        public void Use_EmptySlot_ReturnsFalse()
        {
            var result = _context.Handler.Handle(new UseItemCommand(_context.InventoryPath, 0, true));

            Assert.IsFalse(result);
        }

        [Test]
        public void Use_DeadEntity_ReturnsFalseAndKeepsItem()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 3));
            _context.Player.GetModule<RestrictionStateModule>().Add(RestrictionState.Dead);

            var result = _context.Handler.Handle(new UseItemCommand(_context.InventoryPath, 0, true));

            Assert.IsFalse(result);
            Assert.AreEqual(3, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
        }

        private void FillInventory()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_scroll, 10));
            _context.Inventory.AddToSlot(new InventorySlot(1), _context.CreateStack(_scroll, 10));
        }

        private static UsableTrait CreateUsableTrait(bool consumable, float cooldown)
        {
            var trait = new UsableTrait();
            ItemTestContext.SetAutoProperty(trait, nameof(UsableTrait.Consumable), consumable);
            ItemTestContext.SetAutoProperty(trait, nameof(UsableTrait.Cooldown), cooldown);
            return trait;
        }
    }
}
