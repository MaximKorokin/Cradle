using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.Traits;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Items.Commands
{
    public sealed class TransferCommandsTests
    {
        private const int InventoryCapacity = 4;

        private ItemCommandTestContext _context;
        private ItemDefinition _potion;
        private ItemDefinition _sword;
        private ItemDefinition _questItem;
        private ItemDefinition _cursedHelmet;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemCommandTestContext(InventoryCapacity);
            _potion = _context.Items.CreateItem("Potion", 10);
            _sword = _context.Items.CreateItem("Sword", 1, ItemTestContext.CreateEquippableTrait(EquipmentSlotType.Weapon));
            _questItem = _context.Items.CreateItem("Quest Item", 1, ItemTestContext.CreateRestrictionTrait(ItemRestrictions.Unstorable));
            _cursedHelmet = _context.Items.CreateItem(
                "Cursed Helmet",
                1,
                ItemTestContext.CreateEquippableTrait(EquipmentSlotType.Helmet),
                ItemTestContext.CreateRestrictionTrait(ItemRestrictions.Unstorable));
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void TransferToSlot_WholeStackInsideInventory_MovesStack()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.InventoryPath, 0, _context.InventoryPath, 2, 5));

            Assert.IsTrue(result);
            Assert.IsNull(_context.Inventory.Get(new InventorySlot(0)));
            Assert.AreEqual(5, _context.Inventory.Get(new InventorySlot(2)).Value.Amount);
        }

        [Test]
        public void TransferToSlot_WholeStackOntoOtherItem_SwapsStacks()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 5));
            _context.Inventory.AddToSlot(new InventorySlot(1), _context.CreateStack(_sword, 1));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.InventoryPath, 0, _context.InventoryPath, 1, 5));

            Assert.IsTrue(result);
            Assert.AreEqual(_sword, _context.Inventory.Get(new InventorySlot(0)).Value.Definition);
            Assert.AreEqual(_potion, _context.Inventory.Get(new InventorySlot(1)).Value.Definition);
        }

        [Test]
        public void TransferToSlot_WholeStackOntoSameItem_MergesStacks()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 5));
            _context.Inventory.AddToSlot(new InventorySlot(1), _context.CreateStack(_potion, 3));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.InventoryPath, 0, _context.InventoryPath, 1, 5));

            Assert.IsTrue(result);
            Assert.IsNull(_context.Inventory.Get(new InventorySlot(0)));
            Assert.AreEqual(8, _context.Inventory.Get(new InventorySlot(1)).Value.Amount);
        }

        [Test]
        public void TransferToSlot_PartOfStackOntoOtherItem_ReturnsFalseAndKeepsBoth()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 5));
            _context.Inventory.AddToSlot(new InventorySlot(1), _context.CreateStack(_sword, 1));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.InventoryPath, 0, _context.InventoryPath, 1, 2));

            Assert.IsFalse(result);
            Assert.AreEqual(5, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(_sword, _context.Inventory.Get(new InventorySlot(1)).Value.Definition);
        }

        [Test]
        public void TransferToSlot_MoreThanStackToStorage_MovesWholeStack()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.InventoryPath, 0, _context.StoragePath, 0, 9));

            Assert.IsTrue(result);
            Assert.IsNull(_context.Inventory.Get(new InventorySlot(0)));
            Assert.AreEqual(5, _context.Storage.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void TransferToSlot_PartOfStackToStorage_SplitsStack()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.InventoryPath, 0, _context.StoragePath, 0, 2));

            Assert.IsTrue(result);
            Assert.AreEqual(3, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(2, _context.Storage.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void TransferToSlot_EmptySourceSlot_ReturnsFalse()
        {
            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.InventoryPath, 0, _context.StoragePath, 0, 1));

            Assert.IsFalse(result);
        }

        [Test]
        public void TransferToSlot_UnstorableItemToStorage_ReturnsFalseAndKeepsItem()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_questItem, 1));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.InventoryPath, 0, _context.StoragePath, 0, 1));

            Assert.IsFalse(result);
            ItemAssert.Stack(_context.Inventory.Get(new InventorySlot(0)), _questItem, 1);
            Assert.IsNull(_context.Storage.Get(new InventorySlot(0)));
        }

        [Test]
        public void TransferToSlot_UnstorableItemInsideInventory_MovesItem()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_questItem, 1));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.InventoryPath, 0, _context.InventoryPath, 2, 1));

            Assert.IsTrue(result);
            ItemAssert.Stack(_context.Inventory.Get(new InventorySlot(2)), _questItem, 1);
        }

        [Test]
        public void TransferToSlot_StorageStackOntoUnstorableItem_DoesNotSwap()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_questItem, 1));
            _context.Storage.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 2));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.StoragePath, 0, _context.InventoryPath, 0, 2));

            Assert.IsFalse(result);
            Assert.AreEqual(_questItem, _context.Inventory.Get(new InventorySlot(0)).Value.Definition);
            Assert.AreEqual(_potion, _context.Storage.Get(new InventorySlot(0)).Value.Definition);
        }

        [Test]
        public void TransferToSlot_UnstorableStackFromStorageOntoSameStack_MergesStacks()
        {
            var shard = _context.Items.CreateItem("Quest Shard", 10, ItemTestContext.CreateRestrictionTrait(ItemRestrictions.Unstorable));
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(shard, 3));
            _context.Storage.AddToSlot(new InventorySlot(0), _context.CreateStack(shard, 2));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(_context.StoragePath, 0, _context.InventoryPath, 0, 2));

            Assert.IsTrue(result);
            Assert.AreEqual(5, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
            Assert.IsNull(_context.Storage.Get(new InventorySlot(0)));
        }

        [Test]
        public void Unequip_UnstorableItemToStorage_KeepsItEquipped()
        {
            _context.Equipment.AddToSlot(ItemCommandTestContext.HelmetSlot, _context.CreateStack(_cursedHelmet, 1));

            var result = _context.Handler.Handle(new UnequipToContainerCommand(
                _context.StoragePath, _context.EquipmentPath, ItemCommandTestContext.HelmetSlot.ToInt64()));

            Assert.IsFalse(result);
            ItemAssert.Stack(_context.Equipment.Get(ItemCommandTestContext.HelmetSlot), _cursedHelmet, 1);
        }

        [Test]
        public void TransferToSlot_EquippedItemToInventory_Unequips()
        {
            _context.Equipment.AddToSlot(ItemCommandTestContext.WeaponSlot, _context.CreateStack(_sword, 1));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(
                _context.EquipmentPath, ItemCommandTestContext.WeaponSlot.ToInt64(), _context.InventoryPath, 1, 1));

            Assert.IsTrue(result);
            Assert.IsNull(_context.Equipment.Get(ItemCommandTestContext.WeaponSlot));
            Assert.AreEqual(_sword, _context.Inventory.Get(new InventorySlot(1)).Value.Definition);
        }

        [Test]
        public void TransferToSlot_EquippedUnstorableItemToInventory_Unequips()
        {
            _context.Equipment.AddToSlot(ItemCommandTestContext.HelmetSlot, _context.CreateStack(_cursedHelmet, 1));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(
                _context.EquipmentPath, ItemCommandTestContext.HelmetSlot.ToInt64(), _context.InventoryPath, 1, 1));

            Assert.IsTrue(result);
            Assert.IsNull(_context.Equipment.Get(ItemCommandTestContext.HelmetSlot));
        }

        [Test]
        public void TransferToSlot_InventoryToMatchingEquipmentSlot_Equips()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_sword, 1));

            var result = _context.Handler.Handle(new TransferToContainerSlotCommand(
                _context.InventoryPath, 0, _context.EquipmentPath, ItemCommandTestContext.WeaponSlot.ToInt64(), 1));

            Assert.IsTrue(result);
            Assert.AreEqual(_sword, _context.Equipment.Get(ItemCommandTestContext.WeaponSlot).Value.Definition);
        }

        [Test]
        public void Transfer_UnstorableItemToStorage_ReturnsFalseAndKeepsItem()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_questItem, 1));

            var result = _context.Handler.Handle(new TransferToContainerCommand(_context.InventoryPath, 0, _context.StoragePath, 1));

            Assert.IsFalse(result);
            ItemAssert.Stack(_context.Inventory.Get(new InventorySlot(0)), _questItem, 1);
        }

        [Test]
        public void Transfer_PartOfStackToStorage_MovesAmount()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(new TransferToContainerCommand(_context.InventoryPath, 0, _context.StoragePath, 3));

            Assert.IsTrue(result);
            Assert.AreEqual(2, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(3, _context.Storage.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void Equip_FromStorageOverUnstorableItem_KeepsBothInPlace()
        {
            var cap = _context.Items.CreateEquipment("Cap", EquipmentSlotType.Helmet);
            _context.Equipment.AddToSlot(ItemCommandTestContext.HelmetSlot, _context.CreateStack(_cursedHelmet, 1));
            _context.Storage.AddToSlot(new InventorySlot(0), _context.CreateStack(cap, 1));

            var result = _context.Handler.Handle(new EquipFromContainerCommand(
                _context.StoragePath, 0, _context.EquipmentPath, ItemCommandTestContext.HelmetSlot.ToInt64()));

            // The swap would put the unstorable helmet into storage
            Assert.IsFalse(result);
            Assert.AreEqual(_cursedHelmet, _context.Equipment.Get(ItemCommandTestContext.HelmetSlot).Value.Definition);
            Assert.AreEqual(cap, _context.Storage.Get(new InventorySlot(0)).Value.Definition);
        }

        [Test]
        public void Transfer_FromStorageIntoEquipmentOverUnstorableItem_KeepsBothInPlace()
        {
            var cap = _context.Items.CreateEquipment("Cap", EquipmentSlotType.Helmet);
            _context.Equipment.AddToSlot(ItemCommandTestContext.HelmetSlot, _context.CreateStack(_cursedHelmet, 1));
            _context.Storage.AddToSlot(new InventorySlot(0), _context.CreateStack(cap, 1));

            var result = _context.Handler.Handle(new TransferToContainerCommand(_context.StoragePath, 0, _context.EquipmentPath, 1));

            Assert.IsFalse(result);
            Assert.AreEqual(_cursedHelmet, _context.Equipment.Get(ItemCommandTestContext.HelmetSlot).Value.Definition);
            Assert.AreEqual(cap, _context.Storage.Get(new InventorySlot(0)).Value.Definition);
        }

        [Test]
        public void Equip_MatchingSlot_MovesItemToEquipment()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_sword, 1));

            var result = _context.Handler.Handle(new EquipFromContainerCommand(
                _context.InventoryPath, 0, _context.EquipmentPath, ItemCommandTestContext.WeaponSlot.ToInt64()));

            Assert.IsTrue(result);
            Assert.IsNull(_context.Inventory.Get(new InventorySlot(0)));
            ItemAssert.Stack(_context.Equipment.Get(ItemCommandTestContext.WeaponSlot), _sword, 1);
        }

        [Test]
        public void Equip_OccupiedSlot_SwapsOldItemIntoInventory()
        {
            var axe = _context.Items.CreateItem("Axe", 1, ItemTestContext.CreateEquippableTrait(EquipmentSlotType.Weapon));
            _context.Equipment.AddToSlot(ItemCommandTestContext.WeaponSlot, _context.CreateStack(_sword, 1));
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(axe, 1));

            var result = _context.Handler.Handle(new EquipFromContainerCommand(
                _context.InventoryPath, 0, _context.EquipmentPath, ItemCommandTestContext.WeaponSlot.ToInt64()));

            Assert.IsTrue(result);
            Assert.AreEqual(axe, _context.Equipment.Get(ItemCommandTestContext.WeaponSlot).Value.Definition);
            Assert.AreEqual(_sword, _context.Inventory.Get(new InventorySlot(0)).Value.Definition);
        }

        [Test]
        public void Equip_WrongSlot_ReturnsFalseAndKeepsItem()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_sword, 1));

            var result = _context.Handler.Handle(new EquipFromContainerCommand(
                _context.InventoryPath, 0, _context.EquipmentPath, ItemCommandTestContext.HelmetSlot.ToInt64()));

            Assert.IsFalse(result);
            ItemAssert.Stack(_context.Inventory.Get(new InventorySlot(0)), _sword, 1);
            Assert.IsNull(_context.Equipment.Get(ItemCommandTestContext.HelmetSlot));
        }

        [Test]
        public void Equip_NotEquippableItem_ReturnsFalse()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 1));

            var result = _context.Handler.Handle(new EquipFromContainerCommand(
                _context.InventoryPath, 0, _context.EquipmentPath, ItemCommandTestContext.WeaponSlot.ToInt64()));

            Assert.IsFalse(result);
        }

        [Test]
        public void Unequip_EmptySlot_ReturnsFalse()
        {
            var result = _context.Handler.Handle(new UnequipToContainerCommand(
                _context.InventoryPath, _context.EquipmentPath, ItemCommandTestContext.WeaponSlot.ToInt64()));

            Assert.IsFalse(result);
        }

        [Test]
        public void Unequip_FullInventory_ReturnsFalseAndKeepsItemEquipped()
        {
            _context.Equipment.AddToSlot(ItemCommandTestContext.WeaponSlot, _context.CreateStack(_sword, 1));
            for (int i = 0; i < InventoryCapacity; i++)
            {
                _context.Inventory.AddToSlot(new InventorySlot(i), _context.CreateStack(_potion, 10));
            }

            var result = _context.Handler.Handle(new UnequipToContainerCommand(
                _context.InventoryPath, _context.EquipmentPath, ItemCommandTestContext.WeaponSlot.ToInt64()));

            Assert.IsFalse(result);
            ItemAssert.Stack(_context.Equipment.Get(ItemCommandTestContext.WeaponSlot), _sword, 1);
        }

        [Test]
        public void Unequip_FreeInventorySpace_MovesItemToInventory()
        {
            _context.Equipment.AddToSlot(ItemCommandTestContext.WeaponSlot, _context.CreateStack(_sword, 1));

            var result = _context.Handler.Handle(new UnequipToContainerCommand(
                _context.InventoryPath, _context.EquipmentPath, ItemCommandTestContext.WeaponSlot.ToInt64()));

            Assert.IsTrue(result);
            Assert.IsNull(_context.Equipment.Get(ItemCommandTestContext.WeaponSlot));
            Assert.AreEqual(_sword, _context.Inventory.Get(new InventorySlot(0)).Value.Definition);
        }
    }
}
