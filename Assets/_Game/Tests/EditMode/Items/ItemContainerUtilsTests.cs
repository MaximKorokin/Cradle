using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Shared.Utils;
using NUnit.Framework;
using System.Linq;

namespace Assets._Game.Tests.EditMode.Items
{
    public sealed class ItemContainerUtilsTests
    {
        private readonly EquipmentSlotKey _weaponSlot = new(EquipmentSlotType.Weapon, 0);
        private readonly EquipmentSlotKey _offHandSlot = new(EquipmentSlotType.OffHand, 0);

        private ItemTestContext _context;
        private ItemDefinition _potion;
        private ItemDefinition _arrow;
        private ItemDefinition _sword;
        private ItemDefinition _axe;
        private ItemDefinition _greatsword;
        private ItemDefinition _shield;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemTestContext();
            _potion = _context.CreateItem("Potion", 10);
            _arrow = _context.CreateItem("Arrow", 50);
            _sword = _context.CreateEquipment("Sword", EquipmentSlotType.Weapon);
            _axe = _context.CreateEquipment("Axe", EquipmentSlotType.Weapon);
            _greatsword = _context.CreateEquipment("Greatsword", EquipmentSlotType.Weapon, EquipmentSlotType.OffHand);
            _shield = _context.CreateEquipment("Shield", EquipmentSlotType.OffHand);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void MoveAmount_WholeStackToEmptyContainer_MovesEverything()
        {
            var from = CreateInventoryWith(2, (0, _potion, 6));
            var to = _context.CreateInventory(2);

            int moved = ItemContainerUtils.MoveAmount(from, new InventorySlot(0), to, 6);

            Assert.AreEqual(6, moved);
            Assert.IsNull(from.Get(new InventorySlot(0)));
            Assert.AreEqual(6, to.Count(ItemKey.From(_potion, null)));
        }

        [Test]
        public void MoveAmount_PartOfStack_SplitsStack()
        {
            var from = CreateInventoryWith(2, (0, _potion, 6));
            var to = _context.CreateInventory(2);

            int moved = ItemContainerUtils.MoveAmount(from, new InventorySlot(0), to, 2);

            Assert.AreEqual(2, moved);
            Assert.AreEqual(4, from.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(2, to.Count(ItemKey.From(_potion, null)));
        }

        [Test]
        public void MoveAmount_AmountAboveStack_MovesOnlyStack()
        {
            var from = CreateInventoryWith(2, (0, _potion, 6));
            var to = _context.CreateInventory(2);

            int moved = ItemContainerUtils.MoveAmount(from, new InventorySlot(0), to, 100);

            Assert.AreEqual(6, moved);
            Assert.IsNull(from.Get(new InventorySlot(0)));
        }

        [Test]
        public void MoveAmount_TargetFull_MovesNothingAndKeepsSource()
        {
            var from = CreateInventoryWith(1, (0, _potion, 6));
            var to = CreateInventoryWith(1, (0, _arrow, 1));

            int moved = ItemContainerUtils.MoveAmount(from, new InventorySlot(0), to, 6);

            Assert.AreEqual(0, moved);
            Assert.AreEqual(6, from.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(0, to.Count(ItemKey.From(_potion, null)));
        }

        [Test]
        public void MoveAmount_TargetAcceptsPart_RemainderStaysInSourceSlot()
        {
            var from = CreateInventoryWith(1, (0, _potion, 6));
            var to = CreateInventoryWith(1, (0, _potion, 8));

            int moved = ItemContainerUtils.MoveAmount(from, new InventorySlot(0), to, 6);

            Assert.AreEqual(2, moved);
            Assert.AreEqual(4, from.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(10, to.Get(new InventorySlot(0)).Value.Amount);
        }

        [TestCase(0)]
        [TestCase(-4)]
        public void MoveAmount_NonPositiveAmount_MovesNothing(int amount)
        {
            var from = CreateInventoryWith(1, (0, _potion, 6));
            var to = _context.CreateInventory(1);

            int moved = ItemContainerUtils.MoveAmount(from, new InventorySlot(0), to, amount);

            Assert.AreEqual(0, moved);
            Assert.AreEqual(6, from.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void MoveAmount_EmptySourceSlot_MovesNothing()
        {
            var from = _context.CreateInventory(1);
            var to = _context.CreateInventory(1);

            Assert.AreEqual(0, ItemContainerUtils.MoveAmount(from, new InventorySlot(0), to, 1));
            Assert.AreEqual(0, ItemContainerUtils.MoveAmount(from, 0L, to, 0L, 1));
        }

        [Test]
        public void MoveAmount_ToOccupiedSlotWithDifferentItem_MovesNothing()
        {
            var from = CreateInventoryWith(1, (0, _potion, 6));
            var to = CreateInventoryWith(2, (1, _arrow, 3));

            int moved = ItemContainerUtils.MoveAmount(from, 0L, to, 1L, 6);

            Assert.AreEqual(0, moved);
            Assert.AreEqual(6, from.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(_arrow, to.Get(new InventorySlot(1)).Value.Definition);
        }

        [Test]
        public void MoveAmount_NegativeTargetSlot_LetsTargetChoosePlacement()
        {
            var from = CreateInventoryWith(1, (0, _potion, 6));
            var to = CreateInventoryWith(3, (0, _arrow, 3));

            int moved = ItemContainerUtils.MoveAmount(from, 0L, to, -1L, 6);

            Assert.AreEqual(6, moved);
            Assert.AreEqual(6, to.Get(new InventorySlot(1)).Value.Amount);
        }

        [Test]
        public void MoveAmount_WithinContainerToEmptySlot_SplitsStack()
        {
            var inventory = CreateInventoryWith(2, (0, _potion, 6));

            int moved = ItemContainerUtils.MoveAmount(inventory, 0L, 1L, 2);

            Assert.AreEqual(2, moved);
            Assert.AreEqual(4, inventory.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(2, inventory.Get(new InventorySlot(1)).Value.Amount);
        }

        [Test]
        public void MoveAmount_EnchantedItem_KeepsInstanceData()
        {
            var from = _context.CreateInventory(1);
            from.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_sword, 1, new EnchantInstanceData(3)));
            var to = _context.CreateInventory(1);

            ItemContainerUtils.MoveAmount(from, new InventorySlot(0), to, 1);

            var movedData = (EnchantInstanceData)to.Get(new InventorySlot(0)).Value.InstanceData;
            Assert.AreEqual(3, movedData.Level);
        }

        [Test]
        public void TrySwapBetweenContainerSlots_DifferentItemsInDifferentContainers_SwapsThem()
        {
            var from = CreateInventoryWith(1, (0, _potion, 6));
            var to = CreateInventoryWith(1, (0, _arrow, 30));

            bool swapped = ItemContainerUtils.TrySwapBetweenContainerSlots(from, 0L, to, 0L);

            Assert.IsTrue(swapped);
            Assert.AreEqual(_arrow, from.Get(new InventorySlot(0)).Value.Definition);
            Assert.AreEqual(30, from.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(_potion, to.Get(new InventorySlot(0)).Value.Definition);
            Assert.AreEqual(6, to.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void TrySwapBetweenContainerSlots_SameItemThatFits_MergesStacks()
        {
            var from = CreateInventoryWith(1, (0, _potion, 3));
            var to = CreateInventoryWith(1, (0, _potion, 5));

            bool swapped = ItemContainerUtils.TrySwapBetweenContainerSlots(from, 0L, to, 0L);

            Assert.IsTrue(swapped);
            Assert.IsNull(from.Get(new InventorySlot(0)));
            Assert.AreEqual(8, to.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void TrySwapBetweenContainerSlots_SameItemThatDoesNotFit_SwapsWithoutLosingItems()
        {
            var from = CreateInventoryWith(1, (0, _potion, 7));
            var to = CreateInventoryWith(1, (0, _potion, 5));

            bool swapped = ItemContainerUtils.TrySwapBetweenContainerSlots(from, 0L, to, 0L);

            Assert.IsTrue(swapped);
            Assert.AreEqual(5, from.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(7, to.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void TrySwapBetweenContainerSlots_SameContainer_UsesInventorySwap()
        {
            var inventory = CreateInventoryWith(2, (0, _potion, 3), (1, _arrow, 9));

            bool swapped = ItemContainerUtils.TrySwapBetweenContainerSlots(inventory, 0L, inventory, 1L);

            Assert.IsTrue(swapped);
            Assert.AreEqual(_arrow, inventory.Get(new InventorySlot(0)).Value.Definition);
            Assert.AreEqual(_potion, inventory.Get(new InventorySlot(1)).Value.Definition);
        }

        [Test]
        public void TrySwapBetweenContainerSlots_ToEmptySlotInOtherContainer_MovesStack()
        {
            var from = CreateInventoryWith(1, (0, _potion, 3));
            var to = _context.CreateInventory(2);

            bool swapped = ItemContainerUtils.TrySwapBetweenContainerSlots(from, 0L, to, 1L);

            Assert.IsTrue(swapped);
            Assert.IsNull(from.Get(new InventorySlot(0)));
            Assert.AreEqual(3, to.Get(new InventorySlot(1)).Value.Amount);
        }

        [Test]
        public void TrySwapBetweenContainerSlots_InvalidRequests_ReturnFalse()
        {
            var from = CreateInventoryWith(1, (0, _potion, 3));
            var to = _context.CreateInventory(1);

            Assert.IsFalse(ItemContainerUtils.TrySwapBetweenContainerSlots(null, 0L, to, 0L));
            Assert.IsFalse(ItemContainerUtils.TrySwapBetweenContainerSlots(from, -1L, to, 0L));
            Assert.IsFalse(ItemContainerUtils.TrySwapBetweenContainerSlots(from, 0L, from, 0L));
            Assert.IsFalse(ItemContainerUtils.TrySwapBetweenContainerSlots(to, 0L, _context.CreateInventory(1), 0L));
            Assert.AreEqual(3, from.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void TrySwapBetweenContainerSlots_TargetSlotOutOfRange_KeepsSourceIntact()
        {
            var from = CreateInventoryWith(1, (0, _potion, 3));
            var to = _context.CreateInventory(1);

            bool swapped = ItemContainerUtils.TrySwapBetweenContainerSlots(from, 0L, to, 5L);

            Assert.IsFalse(swapped);
            Assert.AreEqual(3, from.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void Has_SeveralStacks_ComparesTotalAmount()
        {
            var inventory = CreateInventoryWith(2, (0, _potion, 10), (1, _potion, 2));

            Assert.IsTrue(inventory.Has(ItemKey.From(_potion, null), 12));
            Assert.IsFalse(inventory.Has(ItemKey.From(_potion, null), 13));
            Assert.IsTrue(inventory.Has(ItemKey.From(_arrow, null), 0));
        }

        [Test]
        public void MoveToEquipmentSlot_NoSlotRequested_EquipsIntoMatchingSlot()
        {
            var inventory = CreateInventoryWith(2, (0, _sword, 1));
            var equipment = CreateEquipment();

            int equipped = ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(0), equipment, null, null);

            Assert.AreEqual(1, equipped);
            Assert.IsNull(inventory.Get(new InventorySlot(0)));
            Assert.AreEqual(_sword, equipment.Get(_weaponSlot).Value.Definition);
        }

        [Test]
        public void MoveToEquipmentSlot_NotEquippableItem_ReturnsZero()
        {
            var inventory = CreateInventoryWith(1, (0, _potion, 3));
            var equipment = CreateEquipment();

            int equipped = ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(0), equipment, null, null);

            Assert.AreEqual(0, equipped);
            Assert.AreEqual(3, inventory.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void MoveToEquipmentSlot_EmptySourceSlot_ReturnsZero()
        {
            var inventory = _context.CreateInventory(1);
            var equipment = CreateEquipment();

            Assert.AreEqual(0, ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(0), equipment, _weaponSlot, null));
        }

        [Test]
        public void MoveToEquipmentSlot_WrongRequestedSlot_ReturnsZero()
        {
            var inventory = CreateInventoryWith(1, (0, _sword, 1));
            var equipment = CreateEquipment();

            int equipped = ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(0), equipment, _offHandSlot, null);

            Assert.AreEqual(0, equipped);
            ItemAssert.Stack(inventory.Get(new InventorySlot(0)), _sword, 1);
            Assert.IsNull(equipment.Get(_offHandSlot));
        }

        [Test]
        public void MoveToEquipmentSlot_SlotOccupied_SwapsOldItemIntoSourceSlot()
        {
            var inventory = CreateInventoryWith(2, (0, _axe, 1));
            var equipment = CreateEquipment();
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, 1));

            int equipped = ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(0), equipment, _weaponSlot, null);

            Assert.AreEqual(1, equipped);
            Assert.AreEqual(_axe, equipment.Get(_weaponSlot).Value.Definition);
            Assert.AreEqual(_sword, inventory.Get(new InventorySlot(0)).Value.Definition);
        }

        [Test]
        public void MoveToEquipmentSlot_SlotOccupiedAndInventoryFull_SwapsThroughSourceSlot()
        {
            var inventory = CreateInventoryWith(1, (0, _axe, 1));
            var equipment = CreateEquipment();
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, 1));

            int equipped = ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(0), equipment, _weaponSlot, null);

            Assert.AreEqual(1, equipped);
            Assert.AreEqual(_axe, equipment.Get(_weaponSlot).Value.Definition);
            Assert.AreEqual(_sword, inventory.Get(new InventorySlot(0)).Value.Definition);
        }

        [Test]
        public void MoveToEquipmentSlot_TwoHandedReplacesWeaponAndShield_ReturnsBothToInventory()
        {
            var inventory = CreateInventoryWith(3, (0, _greatsword, 1));
            var equipment = CreateEquipment();
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, 1));
            equipment.AddToSlot(_offHandSlot, ItemTestContext.CreateSnapshot(_shield, 1));

            int equipped = ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(0), equipment, _weaponSlot, null);

            Assert.AreEqual(1, equipped);
            Assert.AreEqual(_greatsword, equipment.Get(_weaponSlot).Value.Definition);
            Assert.IsNull(equipment.Get(_offHandSlot));
            Assert.AreEqual(1, inventory.Count(ItemKey.From(_sword, null)));
            Assert.AreEqual(1, inventory.Count(ItemKey.From(_shield, null)));
            Assert.AreEqual(0, inventory.Count(ItemKey.From(_greatsword, null)));
        }

        [Test]
        public void MoveToEquipmentSlot_TwoHandedWithoutRoomForDisplacedItems_ChangesNothing()
        {
            var inventory = CreateInventoryWith(1, (0, _greatsword, 1));
            var equipment = CreateEquipment();
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, 1));
            equipment.AddToSlot(_offHandSlot, ItemTestContext.CreateSnapshot(_shield, 1));

            int equipped = ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(0), equipment, _weaponSlot, null);

            Assert.AreEqual(0, equipped);
            Assert.AreEqual(_greatsword, inventory.Get(new InventorySlot(0)).Value.Definition);
            Assert.AreEqual(_sword, equipment.Get(_weaponSlot).Value.Definition);
            Assert.AreEqual(_shield, equipment.Get(_offHandSlot).Value.Definition);
        }

        [Test]
        public void MoveToEquipmentSlot_ShieldWhileTwoHandedEquipped_ReplacesTwoHanded()
        {
            var inventory = CreateInventoryWith(2, (0, _shield, 1));
            var equipment = CreateEquipment();
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_greatsword, 1));

            int equipped = ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(0), equipment, _offHandSlot, null);

            Assert.AreEqual(1, equipped);
            Assert.AreEqual(_shield, equipment.Get(_offHandSlot).Value.Definition);
            Assert.IsNull(equipment.Get(_weaponSlot));
            Assert.AreEqual(_greatsword, inventory.Get(new InventorySlot(0)).Value.Definition);
        }

        [Test]
        public void MoveToEquipmentSlot_ChainedSwaps_NeitherDuplicatesNorLosesItems()
        {
            var inventory = CreateInventoryWith(3, (0, _greatsword, 1), (1, _axe, 1));
            var equipment = CreateEquipment();
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, 1));
            equipment.AddToSlot(_offHandSlot, ItemTestContext.CreateSnapshot(_shield, 1));

            int firstEquipped = ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(0), equipment, _weaponSlot, null);
            int secondEquipped = ItemContainerUtils.MoveToEquipmentSlot(inventory, new InventorySlot(1), equipment, _weaponSlot, null);

            Assert.AreEqual(1, firstEquipped);
            Assert.AreEqual(1, secondEquipped);
            Assert.AreEqual(_axe, equipment.Get(_weaponSlot).Value.Definition);
            Assert.IsNull(equipment.Get(_offHandSlot));
            foreach (var definition in new[] { _greatsword, _axe, _sword, _shield })
            {
                var key = ItemKey.From(definition, null);
                Assert.AreEqual(1, inventory.Count(key) + equipment.Count(key), definition.Name);
            }
        }

        [Test]
        public void MoveAmount_UnequipIntoFullInventory_KeepsItemEquipped()
        {
            var inventory = CreateInventoryWith(1, (0, _potion, 1));
            var equipment = CreateEquipment();
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, 1));

            int moved = ItemContainerUtils.MoveAmount(equipment, _weaponSlot, inventory, 1);

            Assert.AreEqual(0, moved);
            Assert.AreEqual(_sword, equipment.Get(_weaponSlot).Value.Definition);
        }

        [Test]
        public void MoveAmount_UnequipTwoHanded_UnblocksOffHand()
        {
            var inventory = _context.CreateInventory(2);
            var equipment = CreateEquipment();
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_greatsword, 1));

            int moved = ItemContainerUtils.MoveAmount(equipment, _weaponSlot, inventory, 1);

            Assert.AreEqual(1, moved);
            CollectionAssert.IsEmpty(equipment.EnumerateBlockedSlots().ToList());
            Assert.AreEqual(1, equipment.AddToSlot(_offHandSlot, ItemTestContext.CreateSnapshot(_shield, 1)));
        }

        private InventoryModel CreateInventoryWith(int capacity, params (int Index, ItemDefinition Definition, int Amount)[] stacks)
        {
            var inventory = _context.CreateInventory(capacity);
            foreach (var (index, definition, amount) in stacks)
            {
                inventory.AddToSlot(new InventorySlot(index), ItemTestContext.CreateSnapshot(definition, amount));
            }

            return inventory;
        }

        private EquipmentModel CreateEquipment()
        {
            return _context.CreateEquipmentModel(EquipmentSlotType.Weapon, EquipmentSlotType.OffHand);
        }
    }
}
