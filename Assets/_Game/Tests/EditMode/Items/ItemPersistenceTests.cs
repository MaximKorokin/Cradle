using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.Traits;
using NUnit.Framework;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Items
{
    public sealed class ItemPersistenceTests
    {
        private ItemTestContext _context;
        private ItemDefinition _potion;
        private ItemDefinition _enchantableSword;
        private InventoryModelFactory _inventoryModelFactory;
        private EquipmentModelFactory _equipmentModelFactory;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemTestContext();
            _potion = _context.CreateItem("Potion", 10);
            _enchantableSword = _context.CreateItem(
                "Enchantable sword",
                1,
                ItemTestContext.CreateEquippableTrait(EquipmentSlotType.Weapon),
                new EnchantableTrait());
            _inventoryModelFactory = new InventoryModelFactory(_context.ItemStackFactory);
            _equipmentModelFactory = new EquipmentModelFactory(_context.ItemStackFactory);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void TryLoad_SavedPlainStack_RestoresDefinitionAndAmount()
        {
            var save = _context.ItemStackFactory.Save(ItemTestContext.CreateSnapshot(_potion, 7, new EmptyInstanceData()));

            Assert.IsTrue(_context.ItemStackFactory.TryLoad(save, out var restored));

            Assert.AreEqual(_potion, restored.Definition);
            Assert.AreEqual(7, restored.Amount);
        }

        [Test]
        public void TryLoad_SavedStackAboveMaxAmount_KeepsAmountAndLogsWarning()
        {
            var save = _context.ItemStackFactory.Save(ItemTestContext.CreateSnapshot(_potion, 15, new EmptyInstanceData()));
            LogAssert.Expect(LogType.Warning, new Regex("Saved stack of Potion has amount 15 above its MaxAmount 10"));

            Assert.IsTrue(_context.ItemStackFactory.TryLoad(save, out var restored));

            Assert.AreEqual(15, restored.Amount);
        }

        [Test]
        public void TryLoad_SavedEnchantedStack_RestoresEnchantLevel()
        {
            var instanceData = _context.InstanceDataFactory.Create(_enchantableSword.Id);
            Assert.IsTrue(instanceData.TryGet<EnchantInstanceData>(out var enchantData));
            enchantData.Level = 4;
            var save = _context.ItemStackFactory.Save(ItemTestContext.CreateSnapshot(_enchantableSword, 1, instanceData));

            Assert.IsTrue(_context.ItemStackFactory.TryLoad(save, out var restored));

            Assert.IsTrue(restored.InstanceData.TryGet<EnchantInstanceData>(out var restoredEnchant));
            Assert.AreEqual(4, restoredEnchant.Level);
        }

        [Test]
        public void Apply_SavedInventory_RestoresSlotsAndAmounts()
        {
            var inventory = _context.CreateInventory(4);
            inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_potion, 6));
            inventory.AddToSlot(new InventorySlot(3), ItemTestContext.CreateSnapshot(_enchantableSword, 1));
            var save = _inventoryModelFactory.Save(inventory);

            var restored = _inventoryModelFactory.Apply(_inventoryModelFactory.Create(4), save);

            Assert.IsNull(restored.Get(new InventorySlot(0)));
            Assert.AreEqual(6, restored.Get(new InventorySlot(1)).Value.Amount);
            Assert.AreEqual(_enchantableSword, restored.Get(new InventorySlot(3)).Value.Definition);
        }

        [Test]
        public void Apply_NullOrEmptyInventorySave_LeavesInventoryEmpty()
        {
            var fromNull = _inventoryModelFactory.Apply(_inventoryModelFactory.Create(2), null);
            var fromEmpty = _inventoryModelFactory.Apply(_inventoryModelFactory.Create(2), new InventorySave());

            Assert.AreEqual(0, fromNull.Count(ItemKey.From(_potion, null)));
            Assert.IsNull(fromEmpty.Get(new InventorySlot(0)));
        }

        [Test]
        public void Apply_InventorySaveWithUnknownDefinition_SkipsThatItem()
        {
            var save = new InventorySave
            {
                Items = new[]
                {
                    new InventorySlotSave { Slot = 0, Stack = new ItemStackSave { ItemDefinitionId = "deleted-item", Amount = 1 } },
                    new InventorySlotSave { Slot = 1, Stack = _context.ItemStackFactory.Save(ItemTestContext.CreateSnapshot(_potion, 2)) },
                },
            };
            LogAssert.Expect(LogType.Error, new Regex("Skipping saved item deleted-item"));

            var restored = _inventoryModelFactory.Apply(_inventoryModelFactory.Create(2), save);

            Assert.IsNull(restored.Get(new InventorySlot(0)));
            Assert.AreEqual(2, restored.Get(new InventorySlot(1)).Value.Amount);
        }

        [Test]
        public void Apply_EquipmentSaveWithUnknownDefinition_SkipsThatItem()
        {
            var save = new EquipmentSave
            {
                Items = new[]
                {
                    new EquipmentSlotSave { Type = EquipmentSlotType.Weapon, Index = 0, Stack = new ItemStackSave { ItemDefinitionId = "deleted-item", Amount = 1 } },
                },
            };
            LogAssert.Expect(LogType.Error, new Regex("Skipping saved item deleted-item"));

            var restored = _equipmentModelFactory.Apply(_equipmentModelFactory.Create(new[] { EquipmentSlotType.Weapon }), save);

            Assert.IsNull(restored.Get(new EquipmentSlotKey(EquipmentSlotType.Weapon, 0)));
        }

        [Test]
        public void Apply_SavedEquipment_RestoresSlotAndEnchantLevel()
        {
            var equipment = _equipmentModelFactory.Create(new[] { EquipmentSlotType.Weapon, EquipmentSlotType.OffHand });
            var weaponSlot = new EquipmentSlotKey(EquipmentSlotType.Weapon, 0);
            var instanceData = _context.InstanceDataFactory.Create(_enchantableSword.Id);
            Assert.IsTrue(instanceData.TryGet<EnchantInstanceData>(out var enchantData));
            enchantData.Level = 2;
            equipment.AddToSlot(weaponSlot, ItemTestContext.CreateSnapshot(_enchantableSword, 1, instanceData));
            var save = _equipmentModelFactory.Save(equipment);

            var restored = _equipmentModelFactory.Apply(
                _equipmentModelFactory.Create(new[] { EquipmentSlotType.Weapon, EquipmentSlotType.OffHand }),
                save);

            var restoredItem = restored.Get(weaponSlot);
            Assert.AreEqual(_enchantableSword, restoredItem.Value.Definition);
            Assert.IsTrue(restoredItem.Value.InstanceData.TryGet<EnchantInstanceData>(out var restoredEnchant));
            Assert.AreEqual(2, restoredEnchant.Level);
        }

        [Test]
        public void Apply_InstanceDataSaveForTraitTheItemLacks_FallsBackToDefaults()
        {
            var enchantSave = _context.InstanceDataFactory.Save(new EnchantInstanceData(3));

            var instanceData = _context.InstanceDataFactory.Apply(enchantSave, _potion);

            Assert.IsInstanceOf<EmptyInstanceData>(instanceData);
        }
    }
}
