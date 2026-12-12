using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Equipment;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Game.Tests.EditMode.Items
{
    public sealed class EquipmentModelTests
    {
        private readonly EquipmentSlotType[] _defaultSlots =
        {
            EquipmentSlotType.Weapon,
            EquipmentSlotType.OffHand,
            EquipmentSlotType.Helmet,
            EquipmentSlotType.Ring,
            EquipmentSlotType.Ring,
        };

        private readonly EquipmentSlotKey _weaponSlot = new(EquipmentSlotType.Weapon, 0);
        private readonly EquipmentSlotKey _offHandSlot = new(EquipmentSlotType.OffHand, 0);
        private readonly EquipmentSlotKey _helmetSlot = new(EquipmentSlotType.Helmet, 0);
        private readonly EquipmentSlotKey _firstRingSlot = new(EquipmentSlotType.Ring, 0);
        private readonly EquipmentSlotKey _secondRingSlot = new(EquipmentSlotType.Ring, 1);

        private ItemTestContext _context;
        private ItemDefinition _sword;
        private ItemDefinition _greatsword;
        private ItemDefinition _shield;
        private ItemDefinition _helmet;
        private ItemDefinition _ring;
        private ItemDefinition _potion;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemTestContext();
            _sword = _context.CreateEquipment("Sword", EquipmentSlotType.Weapon);
            _greatsword = _context.CreateEquipment("Greatsword", EquipmentSlotType.Weapon, EquipmentSlotType.OffHand);
            _shield = _context.CreateEquipment("Shield", EquipmentSlotType.OffHand);
            _helmet = _context.CreateEquipment("Helmet", EquipmentSlotType.Helmet);
            _ring = _context.CreateEquipment("Ring", EquipmentSlotType.Ring);
            _potion = _context.CreateItem("Potion", 10);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void Constructor_RepeatedSlotTypes_GetIncreasingIndices()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            CollectionAssert.AreEquivalent(
                new[] { _weaponSlot, _offHandSlot, _helmetSlot, _firstRingSlot, _secondRingSlot },
                equipment.Slots);
        }

        [Test]
        public void AddToSlot_MatchingSlot_EquipsItem()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            int added = equipment.AddToSlot(_helmetSlot, ItemTestContext.CreateSnapshot(_helmet, 1));

            Assert.AreEqual(1, added);
            Assert.AreEqual(_helmet, equipment.Get(_helmetSlot).Value.Definition);
        }

        [Test]
        public void AddToSlot_WrongSlotType_AddsNothing()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            int added = equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_helmet, 1));

            Assert.AreEqual(0, added);
            Assert.IsNull(equipment.Get(_weaponSlot));
        }

        [Test]
        public void AddToSlot_NotEquippableItem_AddsNothing()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            int added = equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_potion, 1));

            Assert.AreEqual(0, added);
        }

        [Test]
        public void AddToSlot_SlotMissingFromModel_AddsNothing()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            var thirdRingSlot = new EquipmentSlotKey(EquipmentSlotType.Ring, 2);

            int added = equipment.AddToSlot(thirdRingSlot, ItemTestContext.CreateSnapshot(_ring, 1));

            Assert.AreEqual(0, added);
            Assert.IsFalse(equipment.IsValidSlot(thirdRingSlot));
        }

        [Test]
        public void AddToSlot_SlotOccupiedByDifferentItem_AddsNothing()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, 1));
            var otherSword = _context.CreateEquipment("Other sword", EquipmentSlotType.Weapon);

            int added = equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(otherSword, 1));

            Assert.AreEqual(0, added);
            Assert.AreEqual(_sword, equipment.Get(_weaponSlot).Value.Definition);
        }

        [Test]
        public void AddToSlot_UniqueItemAlreadyEquipped_AddsNothing()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, 1));

            int added = equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, 1));

            Assert.AreEqual(0, added);
            Assert.AreEqual(1, equipment.Get(_weaponSlot).Value.Amount);
        }

        [Test]
        public void AddToSlot_NullDefinition_Throws()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            Assert.Throws<ArgumentNullException>(() => equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(null, 1)));
        }

        [Test]
        public void Add_SeveralRings_FillsRingSlotsInOrderThenStops()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            int first = equipment.Add(ItemTestContext.CreateSnapshot(_ring, 1));
            int second = equipment.Add(ItemTestContext.CreateSnapshot(_ring, 1));
            int third = equipment.Add(ItemTestContext.CreateSnapshot(_ring, 1));

            Assert.AreEqual(1, first);
            Assert.AreEqual(1, second);
            Assert.AreEqual(0, third);
            Assert.IsNotNull(equipment.Get(_firstRingSlot));
            Assert.IsNotNull(equipment.Get(_secondRingSlot));
        }

        [Test]
        public void Add_StackOfRings_EquipsOnePerSlot()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            int added = equipment.Add(ItemTestContext.CreateSnapshot(_ring, 3));

            Assert.AreEqual(2, added);
        }

        [Test]
        public void AddToSlot_TwoHandedWhileOffHandOccupied_AddsNothing()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            equipment.AddToSlot(_offHandSlot, ItemTestContext.CreateSnapshot(_shield, 1));

            int added = equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_greatsword, 1));

            Assert.AreEqual(0, added);
            Assert.AreEqual(0, equipment.PreviewAddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_greatsword, 1)));
            CollectionAssert.AreEquivalent(
                new[] { _offHandSlot },
                equipment.GetConflictingSlots(_weaponSlot, ItemTestContext.CreateSnapshot(_greatsword, 1)));
        }

        [Test]
        public void AddToSlot_OffHandWhileTwoHandedEquipped_AddsNothing()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_greatsword, 1));

            int added = equipment.AddToSlot(_offHandSlot, ItemTestContext.CreateSnapshot(_shield, 1));

            Assert.AreEqual(0, added);
            var blocked = equipment.EnumerateBlockedSlots().Single();
            Assert.AreEqual(_offHandSlot, blocked.BlockedSlot);
            Assert.AreEqual(_weaponSlot, blocked.BlockingSlot);
        }

        [Test]
        public void AddToSlot_OffHandAfterTwoHandedRemoved_EquipsItem()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_greatsword, 1));
            equipment.RemoveFromSlot(_weaponSlot, 1);

            int added = equipment.AddToSlot(_offHandSlot, ItemTestContext.CreateSnapshot(_shield, 1));

            Assert.AreEqual(1, added);
            CollectionAssert.IsEmpty(equipment.EnumerateBlockedSlots().ToList());
        }

        [Test]
        public void AddToSlot_TwoHandedWithoutOffHandSlot_EquipsItem()
        {
            var equipment = _context.CreateEquipmentModel(EquipmentSlotType.Weapon);

            int added = equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_greatsword, 1));

            Assert.AreEqual(1, added);
        }

        [Test]
        public void Add_TwoHandedWeaponWhileOffHandOccupied_AddsNothing()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            equipment.AddToSlot(_offHandSlot, ItemTestContext.CreateSnapshot(_shield, 1));

            int added = equipment.Add(ItemTestContext.CreateSnapshot(_greatsword, 1));

            Assert.AreEqual(0, added);
            Assert.AreEqual(0, equipment.PreviewAdd(ItemTestContext.CreateSnapshot(_greatsword, 1)));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Add_NonPositiveAmount_AddsNothing(int amount)
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            Assert.AreEqual(0, equipment.Add(ItemTestContext.CreateSnapshot(_sword, amount)));
            Assert.AreEqual(0, equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, amount)));
            Assert.IsNull(equipment.Get(_weaponSlot));
        }

        [Test]
        public void Add_DefinitionWithZeroMaxAmount_AddsNothingAndLeavesSlotsEmpty()
        {
            var brokenRing = _context.CreateItem("Broken ring", 0, ItemTestContext.CreateEquippableTrait(EquipmentSlotType.Ring));
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            Assert.AreEqual(0, equipment.Add(ItemTestContext.CreateSnapshot(brokenRing, 2)));
            Assert.AreEqual(0, equipment.AddToSlot(_secondRingSlot, ItemTestContext.CreateSnapshot(brokenRing, 2)));
            Assert.IsNull(equipment.Get(_firstRingSlot));
            Assert.IsNull(equipment.Get(_secondRingSlot));
        }

        [Test]
        public void RemoveFromSlot_EquippedItem_UnequipsAndRaisesUnequipped()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            equipment.AddToSlot(_helmetSlot, ItemTestContext.CreateSnapshot(_helmet, 1));
            var changes = new List<EquipmentChange>();
            equipment.EquipmentChanged += change => changes.Add(change);

            int removed = equipment.RemoveFromSlot(_helmetSlot, 1);

            Assert.AreEqual(1, removed);
            Assert.IsNull(equipment.Get(_helmetSlot));
            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(EquipmentChangeKind.Unequipped, changes[0].Kind);
            Assert.AreEqual(_helmetSlot, changes[0].Slot);
        }

        [Test]
        public void RemoveFromSlot_EmptyOrMissingSlot_RemovesNothing()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            Assert.AreEqual(0, equipment.RemoveFromSlot(_helmetSlot, 1));
            Assert.AreEqual(0, equipment.RemoveFromSlot(new EquipmentSlotKey(EquipmentSlotType.Boots, 0), 1));
        }

        [Test]
        public void Remove_KeyOfEquippedItems_UnequipsThem()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            equipment.Add(ItemTestContext.CreateSnapshot(_ring, 2));

            int removed = equipment.Remove(ItemKey.From(_ring, null), 5);

            Assert.AreEqual(2, removed);
            Assert.IsNull(equipment.Get(_firstRingSlot));
            Assert.IsNull(equipment.Get(_secondRingSlot));
        }

        [Test]
        public void Get_Int64Slot_MatchesKeySlot()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            equipment.AddToSlot(_secondRingSlot, ItemTestContext.CreateSnapshot(_ring, 1));

            Assert.AreEqual(_ring, equipment.Get(_secondRingSlot.ToInt64()).Value.Definition);
            Assert.IsNull(equipment.Get(_firstRingSlot.ToInt64()));
        }

        [Test]
        public void CanEquip_VariousItems_ReturnsTrueOnlyForEquippable()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);

            Assert.IsTrue(equipment.CanEquip(ItemTestContext.CreateSnapshot(_sword, 1)));
            Assert.IsFalse(equipment.CanEquip(ItemTestContext.CreateSnapshot(_potion, 1)));
            Assert.IsFalse(equipment.CanEquip(default));
        }

        [TestCase(EquipmentSlotType.Weapon, 0)]
        [TestCase(EquipmentSlotType.Ring, 1)]
        [TestCase(EquipmentSlotType.Utility, 7)]
        [TestCase(EquipmentSlotType.None, 0)]
        [TestCase(EquipmentSlotType.Back, int.MaxValue)]
        public void FromInt64_ResultOfToInt64_RestoresKey(EquipmentSlotType slotType, int index)
        {
            var key = new EquipmentSlotKey(slotType, index);

            var restored = EquipmentSlotKey.FromInt64(key.ToInt64());

            Assert.AreEqual(key, restored);
        }

        [Test]
        public void ToInt64_MaxIndex_IsNonNegative()
        {
            var key = new EquipmentSlotKey(EquipmentSlotType.Utility, int.MaxValue);

            Assert.GreaterOrEqual(key.ToInt64(), 0);
        }

        [Test]
        public void EquipmentChanged_AddToSlot_ReportsEquipped()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            var changes = new List<EquipmentChange>();
            equipment.EquipmentChanged += change => changes.Add(change);

            equipment.AddToSlot(_helmetSlot, ItemTestContext.CreateSnapshot(_helmet, 1));

            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(EquipmentChangeKind.Equipped, changes[0].Kind);
            Assert.AreEqual(_helmetSlot, changes[0].Slot);
            Assert.AreEqual(_helmet, changes[0].Item.Value.Definition);
        }

        [Test]
        public void EquipmentChanged_InstanceDataChanged_ReportsUpdated()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_sword, 1, new EnchantInstanceData(0)));
            var changes = new List<EquipmentChange>();
            equipment.EquipmentChanged += change => changes.Add(change);

            var storedData = (EnchantInstanceData)equipment.Get(_weaponSlot).Value.InstanceData;
            storedData.Level = 2;

            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(EquipmentChangeKind.Updated, changes[0].Kind);
            Assert.AreEqual(_weaponSlot, changes[0].Slot);
        }

        [Test]
        public void SlotChanged_FailedAddToSlot_IsNotRaised()
        {
            var equipment = _context.CreateEquipmentModel(_defaultSlots);
            int changedCount = 0;
            equipment.SlotChanged += _ => changedCount++;

            equipment.AddToSlot(_weaponSlot, ItemTestContext.CreateSnapshot(_helmet, 1));

            Assert.AreEqual(0, changedCount);
        }
    }
}
