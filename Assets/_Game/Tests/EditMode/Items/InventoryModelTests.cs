using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Inventory;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Game.Tests.EditMode.Items
{
    public sealed class InventoryModelTests
    {
        private ItemTestContext _context;
        private ItemDefinition _potion;
        private ItemDefinition _arrow;
        private ItemDefinition _sword;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemTestContext();
            _potion = _context.CreateItem("Potion", 10);
            _arrow = _context.CreateItem("Arrow", 50);
            _sword = _context.CreateItem("Sword", 1);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Constructor_NonPositiveCapacity_Throws(int capacity)
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => _context.CreateInventory(capacity));
        }

        [Test]
        public void Add_EmptyInventory_PlacesStackIntoFirstSlot()
        {
            var inventory = _context.CreateInventory(3);

            int added = inventory.Add(ItemTestContext.CreateSnapshot(_potion, 4));

            Assert.AreEqual(4, added);
            Assert.AreEqual(4, GetAmount(inventory, 0));
            Assert.IsNull(inventory.Get(new InventorySlot(1)));
        }

        [Test]
        public void Add_MatchingStackExists_FillsItBeforeUsingEmptySlots()
        {
            var inventory = _context.CreateInventory(3);
            inventory.AddToSlot(new InventorySlot(2), ItemTestContext.CreateSnapshot(_potion, 6));

            int added = inventory.Add(ItemTestContext.CreateSnapshot(_potion, 3));

            Assert.AreEqual(3, added);
            Assert.AreEqual(9, GetAmount(inventory, 2));
            Assert.IsNull(inventory.Get(new InventorySlot(0)));
        }

        [Test]
        public void Add_AmountAboveMaxAmount_SplitsIntoSeveralStacks()
        {
            var inventory = _context.CreateInventory(4);

            int added = inventory.Add(ItemTestContext.CreateSnapshot(_potion, 25));

            Assert.AreEqual(25, added);
            CollectionAssert.AreEqual(new[] { 10, 10, 5, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void Add_NotEnoughSpace_AddsOnlyWhatFits()
        {
            var inventory = _context.CreateInventory(2);

            int added = inventory.Add(ItemTestContext.CreateSnapshot(_potion, 25));

            Assert.AreEqual(20, added);
            CollectionAssert.AreEqual(new[] { 10, 10 }, GetAmounts(inventory));
        }

        [Test]
        public void Add_InventoryFullOfOtherItems_AddsNothing()
        {
            var inventory = _context.CreateInventory(2);
            inventory.Add(ItemTestContext.CreateSnapshot(_sword, 2));

            int added = inventory.Add(ItemTestContext.CreateSnapshot(_potion, 1));

            Assert.AreEqual(0, added);
            Assert.AreEqual(0, inventory.Count(ItemKey.From(_potion, null)));
        }

        [Test]
        public void Add_FullMatchingStacksAndNoEmptySlots_AddsNothing()
        {
            var inventory = _context.CreateInventory(1);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 10));

            int added = inventory.Add(ItemTestContext.CreateSnapshot(_potion, 1));

            Assert.AreEqual(0, added);
            Assert.AreEqual(10, GetAmount(inventory, 0));
        }

        [TestCase(0)]
        [TestCase(-5)]
        public void Add_NonPositiveAmount_AddsNothing(int amount)
        {
            var inventory = _context.CreateInventory(2);
            int changedCount = 0;
            inventory.Changed += () => changedCount++;

            int added = inventory.Add(ItemTestContext.CreateSnapshot(_potion, amount));

            Assert.AreEqual(0, added);
            Assert.AreEqual(0, changedCount);
            CollectionAssert.AreEqual(new[] { 0, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void Add_NullDefinition_Throws()
        {
            var inventory = _context.CreateInventory(2);

            Assert.Throws<ArgumentNullException>(() => inventory.Add(ItemTestContext.CreateSnapshot(null, 1)));
        }

        [Test]
        public void Add_DefaultSnapshot_Throws()
        {
            var inventory = _context.CreateInventory(2);

            Assert.Throws<ArgumentNullException>(() => inventory.Add(default));
        }

        [Test]
        public void Add_StackOnlyPolicy_DoesNotUseEmptySlots()
        {
            var inventory = _context.CreateInventory(3);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 8));

            int added = inventory.Add(ItemTestContext.CreateSnapshot(_potion, 5), AddPolicy.StackOnly);

            Assert.AreEqual(2, added);
            CollectionAssert.AreEqual(new[] { 10, 0, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void Add_EmptyOnlyPolicy_DoesNotStackIntoExistingStacks()
        {
            var inventory = _context.CreateInventory(3);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 8));

            int added = inventory.Add(ItemTestContext.CreateSnapshot(_potion, 5), AddPolicy.EmptyOnly);

            Assert.AreEqual(5, added);
            CollectionAssert.AreEqual(new[] { 8, 5, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void Add_UniqueItems_EachUnitTakesItsOwnSlot()
        {
            var inventory = _context.CreateInventory(3);

            int added = inventory.Add(ItemTestContext.CreateSnapshot(_sword, 2));

            Assert.AreEqual(2, added);
            CollectionAssert.AreEqual(new[] { 1, 1, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void Add_DifferentStackingKeys_KeepsSeparateStacks()
        {
            var inventory = _context.CreateInventory(3);

            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 2, new EnchantInstanceData(0)));
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 2, new EnchantInstanceData(1)));

            CollectionAssert.AreEqual(new[] { 2, 2, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void Add_SameStackingKey_MergesStacks()
        {
            var inventory = _context.CreateInventory(3);

            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 2, new EnchantInstanceData(1)));
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 2, new EnchantInstanceData(1)));

            CollectionAssert.AreEqual(new[] { 4, 0, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void Add_SourceInstanceDataChangedLater_StoredDataUnchanged()
        {
            var inventory = _context.CreateInventory(1);
            var sourceData = new EnchantInstanceData(1);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 1, sourceData));

            sourceData.Level = 5;

            var storedData = (EnchantInstanceData)inventory.Get(new InventorySlot(0)).Value.InstanceData;
            Assert.AreEqual(1, storedData.Level);
        }

        [Test]
        public void Add_DefinitionWithZeroMaxAmount_AddsNothingAndLeavesSlotsEmpty()
        {
            var broken = _context.CreateItem("Broken", 0);
            var inventory = _context.CreateInventory(2);

            int added = inventory.Add(ItemTestContext.CreateSnapshot(broken, 3));

            Assert.AreEqual(0, added);
            Assert.IsNull(inventory.Get(new InventorySlot(0)));
            Assert.IsNull(inventory.Get(new InventorySlot(1)));
        }

        [Test]
        public void AddToSlotAndPreviews_DefinitionWithZeroMaxAmount_ReturnZero()
        {
            var broken = _context.CreateItem("Broken", 0);
            var inventory = _context.CreateInventory(2);
            var snapshot = ItemTestContext.CreateSnapshot(broken, 3);

            Assert.AreEqual(0, inventory.PreviewAdd(snapshot));
            Assert.AreEqual(0, inventory.PreviewAddToSlot(new InventorySlot(0), snapshot));
            Assert.AreEqual(0, inventory.AddToSlot(new InventorySlot(0), snapshot));
            Assert.IsNull(inventory.Get(new InventorySlot(0)));
        }

        [TestCase(AddPolicy.StackThenEmpty, 1)]
        [TestCase(AddPolicy.StackThenEmpty, 7)]
        [TestCase(AddPolicy.StackThenEmpty, 40)]
        [TestCase(AddPolicy.StackOnly, 7)]
        [TestCase(AddPolicy.EmptyOnly, 7)]
        [TestCase(AddPolicy.EmptyOnly, 40)]
        public void PreviewAdd_VariousPolicies_MatchesAddWithoutChangingInventory(AddPolicy policy, int amount)
        {
            var inventory = _context.CreateInventory(3);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 6));
            inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_sword, 1));
            var snapshot = ItemTestContext.CreateSnapshot(_potion, amount);

            int preview = inventory.PreviewAdd(snapshot, policy);
            var amountsAfterPreview = GetAmounts(inventory);
            int added = inventory.Add(snapshot, policy);

            CollectionAssert.AreEqual(new[] { 6, 1, 0 }, amountsAfterPreview);
            Assert.AreEqual(added, preview);
        }

        [TestCase(-1)]
        [TestCase(3)]
        [TestCase(100)]
        public void AddToSlot_InvalidSlot_AddsNothing(int index)
        {
            var inventory = _context.CreateInventory(3);

            int added = inventory.AddToSlot(new InventorySlot(index), ItemTestContext.CreateSnapshot(_potion, 1));

            Assert.AreEqual(0, added);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void AddToSlot_SlotHoldsDifferentItem_AddsNothing()
        {
            var inventory = _context.CreateInventory(2);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_arrow, 5));

            int added = inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 1));

            Assert.AreEqual(0, added);
            Assert.AreEqual(_arrow, inventory.Get(new InventorySlot(0)).Value.Definition);
        }

        [Test]
        public void AddToSlot_SlotHoldsSameItem_AddsUpToMaxAmount()
        {
            var inventory = _context.CreateInventory(2);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 7));

            int added = inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 5));

            Assert.AreEqual(3, added);
            CollectionAssert.AreEqual(new[] { 10, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void AddToSlot_EmptySlotAndAmountAboveMax_PutsOnlyMaxAmount()
        {
            var inventory = _context.CreateInventory(2);

            int added = inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_potion, 15));

            Assert.AreEqual(10, added);
            CollectionAssert.AreEqual(new[] { 0, 10 }, GetAmounts(inventory));
        }

        [TestCase(0)]
        [TestCase(-2)]
        public void AddToSlot_NonPositiveAmount_AddsNothing(int amount)
        {
            var inventory = _context.CreateInventory(2);

            int added = inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, amount));

            Assert.AreEqual(0, added);
            Assert.IsNull(inventory.Get(new InventorySlot(0)));
        }

        [TestCase(0, 3)]
        [TestCase(0, 20)]
        [TestCase(1, 1)]
        [TestCase(2, 4)]
        [TestCase(5, 4)]
        public void PreviewAddToSlot_VariousSlots_MatchesAddToSlot(int index, int amount)
        {
            var inventory = _context.CreateInventory(3);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 6));
            inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_arrow, 3));
            var slot = new InventorySlot(index);
            var snapshot = ItemTestContext.CreateSnapshot(_potion, amount);

            int preview = inventory.PreviewAddToSlot(slot, snapshot);
            int added = inventory.AddToSlot(slot, snapshot);

            Assert.AreEqual(added, preview);
        }

        [Test]
        public void Remove_SpansSeveralStacks_RemovesFromEachAndClearsEmptiedSlots()
        {
            var inventory = _context.CreateInventory(3);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 25));

            int removed = inventory.Remove(ItemKey.From(_potion, null), 13);

            Assert.AreEqual(13, removed);
            Assert.IsNull(inventory.Get(new InventorySlot(0)));
            CollectionAssert.AreEqual(new[] { 0, 7, 5 }, GetAmounts(inventory));
            Assert.AreEqual(12, inventory.Count(ItemKey.From(_potion, null)));
        }

        [Test]
        public void Remove_MoreThanAvailable_RemovesEverythingAvailable()
        {
            var inventory = _context.CreateInventory(3);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 12));

            int removed = inventory.Remove(ItemKey.From(_potion, null), 100);

            Assert.AreEqual(12, removed);
            CollectionAssert.AreEqual(new[] { 0, 0, 0 }, GetAmounts(inventory));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Remove_NonPositiveAmount_RemovesNothing(int amount)
        {
            var inventory = _context.CreateInventory(1);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 5));

            int removed = inventory.Remove(ItemKey.From(_potion, null), amount);

            Assert.AreEqual(0, removed);
            Assert.AreEqual(5, GetAmount(inventory, 0));
        }

        [Test]
        public void Remove_MixedStackingKeys_RemovesOnlyMatchingKey()
        {
            var inventory = _context.CreateInventory(3);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 3, new EnchantInstanceData(1)));
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 3));

            int removed = inventory.Remove(ItemKey.From(_potion, null), 10);

            Assert.AreEqual(3, removed);
            CollectionAssert.AreEqual(new[] { 3, 0, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void Remove_MissingItem_RemovesNothing()
        {
            var inventory = _context.CreateInventory(1);
            inventory.Add(ItemTestContext.CreateSnapshot(_arrow, 5));

            int removed = inventory.Remove(ItemKey.From(_potion, null), 1);

            Assert.AreEqual(0, removed);
        }

        [Test]
        public void RemoveFromSlot_PartialAmount_KeepsRestInSlot()
        {
            var inventory = _context.CreateInventory(2);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 5));

            int removed = inventory.RemoveFromSlot(new InventorySlot(0), 2);

            Assert.AreEqual(2, removed);
            Assert.AreEqual(3, GetAmount(inventory, 0));
        }

        [Test]
        public void RemoveFromSlot_WholeStack_ClearsSlot()
        {
            var inventory = _context.CreateInventory(2);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 5));

            int removed = inventory.RemoveFromSlot(new InventorySlot(0), 99);

            Assert.AreEqual(5, removed);
            Assert.IsNull(inventory.Get(new InventorySlot(0)));
        }

        [TestCase(-1, 1)]
        [TestCase(2, 1)]
        [TestCase(1, 1)]
        [TestCase(0, 0)]
        [TestCase(0, -3)]
        public void RemoveFromSlot_InvalidRequest_RemovesNothing(int index, int amount)
        {
            var inventory = _context.CreateInventory(2);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 5));

            int removed = inventory.RemoveFromSlot(new InventorySlot(index), amount);

            Assert.AreEqual(0, removed);
            Assert.AreEqual(5, GetAmount(inventory, 0));
        }

        [Test]
        public void Count_SeveralStacks_ReturnsTotalPerKey()
        {
            var inventory = _context.CreateInventory(4);
            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 23));
            inventory.Add(ItemTestContext.CreateSnapshot(_arrow, 4));

            Assert.AreEqual(23, inventory.Count(ItemKey.From(_potion, null)));
            Assert.AreEqual(4, inventory.Count(ItemKey.From(_arrow, null)));
            Assert.AreEqual(0, inventory.Count(ItemKey.From(_sword, null)));
        }

        [Test]
        public void Swap_TwoOccupiedSlots_ExchangesStacks()
        {
            var inventory = _context.CreateInventory(2);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 3));
            inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_arrow, 7));

            bool swapped = inventory.Swap(new InventorySlot(0), new InventorySlot(1));

            Assert.IsTrue(swapped);
            Assert.AreEqual(_arrow, inventory.Get(new InventorySlot(0)).Value.Definition);
            Assert.AreEqual(_potion, inventory.Get(new InventorySlot(1)).Value.Definition);
        }

        [Test]
        public void Swap_WithEmptySlot_MovesStack()
        {
            var inventory = _context.CreateInventory(2);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 3));

            bool swapped = inventory.Swap(new InventorySlot(0), new InventorySlot(1));

            Assert.IsTrue(swapped);
            CollectionAssert.AreEqual(new[] { 0, 3 }, GetAmounts(inventory));
        }

        [TestCase(0, 0)]
        [TestCase(0, 2)]
        [TestCase(-1, 0)]
        public void Swap_InvalidOrSameSlots_ReturnsFalse(int first, int second)
        {
            var inventory = _context.CreateInventory(2);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 3));

            bool swapped = inventory.Swap(new InventorySlot(first), new InventorySlot(second));

            Assert.IsFalse(swapped);
            CollectionAssert.AreEqual(new[] { 3, 0 }, GetAmounts(inventory));
        }

        [Test]
        public void SlotChanged_InstanceDataChangedAfterSwap_ReportsNewSlot()
        {
            var inventory = _context.CreateInventory(2);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_sword, 1, new EnchantInstanceData(0)));
            inventory.Swap(new InventorySlot(0), new InventorySlot(1));
            var changedSlots = new List<int>();
            inventory.SlotChanged += slot => changedSlots.Add(slot.Index);

            var storedData = (EnchantInstanceData)inventory.Get(new InventorySlot(1)).Value.InstanceData;
            storedData.Level = 1;

            CollectionAssert.AreEqual(new[] { 1 }, changedSlots);
        }

        [Test]
        public void SlotChanged_InstanceDataChangedAfterRemoval_IsNotRaised()
        {
            var inventory = _context.CreateInventory(1);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_sword, 1, new EnchantInstanceData(0)));
            var storedData = (EnchantInstanceData)inventory.Get(new InventorySlot(0)).Value.InstanceData;
            inventory.RemoveFromSlot(new InventorySlot(0), 1);
            int changedCount = 0;
            inventory.SlotChanged += _ => changedCount++;

            storedData.Level = 1;

            Assert.AreEqual(0, changedCount);
        }

        [Test]
        public void Add_SplitIntoSeveralSlots_RaisesSlotChangedForEachSlot()
        {
            var inventory = _context.CreateInventory(3);
            var changedSlots = new List<int>();
            inventory.SlotChanged += slot => changedSlots.Add(slot.Index);

            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 15));

            CollectionAssert.AreEqual(new[] { 0, 1 }, changedSlots);
        }

        [Test]
        public void SortBy_NullSelector_Throws()
        {
            var inventory = _context.CreateInventory(2);

            Assert.Throws<ArgumentNullException>(() => inventory.SortBy(null));
        }

        [Test]
        public void SortBy_ScatteredStacks_SortsAndCompacts()
        {
            var inventory = _context.CreateInventory(4);
            inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_potion, 3));
            inventory.AddToSlot(new InventorySlot(3), ItemTestContext.CreateSnapshot(_arrow, 7));

            inventory.SortBy(snapshot => snapshot.Definition.Name);

            CollectionAssert.AreEqual(new[] { 7, 3, 0, 0 }, GetAmounts(inventory));
            Assert.AreEqual(_arrow, inventory.Get(new InventorySlot(0)).Value.Definition);
        }

        [Test]
        public void SortBy_ScatteredStacks_ReportsEveryChangedSlot()
        {
            var inventory = _context.CreateInventory(4);
            inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_potion, 3));
            inventory.AddToSlot(new InventorySlot(3), ItemTestContext.CreateSnapshot(_arrow, 7));
            var changes = new List<InventoryChange>();
            var changedSlots = new List<int>();
            inventory.InventoryChanged += changes.Add;
            inventory.SlotChanged += slot => changedSlots.Add(slot.Index);

            inventory.SortBy(snapshot => snapshot.Definition.Name);

            CollectionAssert.AreEquivalent(new[] { 0, 3 }, changes.Select(change => change.Slot.Index));
            CollectionAssert.AreEquivalent(new[] { 0, 3 }, changedSlots);
            var added = changes.Single(change => change.Slot.Index == 0);
            Assert.AreEqual(InventoryChangeKind.Added, added.Kind);
            Assert.AreEqual(_arrow, added.Item.Value.Definition);
            var removed = changes.Single(change => change.Slot.Index == 3);
            Assert.AreEqual(InventoryChangeKind.Removed, removed.Kind);
            Assert.AreEqual(_arrow, removed.Item.Value.Definition);
        }

        [Test]
        public void SortBy_SwappedStacks_ReportsBothSlotsAsReplaced()
        {
            var inventory = _context.CreateInventory(2);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 3));
            inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_arrow, 7));
            var changes = new List<InventoryChange>();
            inventory.InventoryChanged += changes.Add;

            inventory.SortBy(snapshot => snapshot.Definition.Name);

            Assert.AreEqual(2, changes.Count);
            Assert.IsTrue(changes.All(change => change.Kind == InventoryChangeKind.Replaced));
            Assert.AreEqual(_arrow, changes.Single(change => change.Slot.Index == 0).Item.Value.Definition);
            Assert.AreEqual(_potion, changes.Single(change => change.Slot.Index == 1).Item.Value.Definition);
        }

        [Test]
        public void SortBy_AlreadySortedWithEmptySlots_DoesNotRaiseChanged()
        {
            var inventory = _context.CreateInventory(3);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_arrow, 7));
            inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_potion, 3));
            int changedCount = 0;
            inventory.Changed += () => changedCount++;

            inventory.SortBy(snapshot => snapshot.Definition.Name);

            Assert.AreEqual(0, changedCount);
        }

        [Test]
        public void SortBy_StackMoved_InstanceDataChangeReportsNewSlot()
        {
            var inventory = _context.CreateInventory(3);
            inventory.AddToSlot(new InventorySlot(2), ItemTestContext.CreateSnapshot(_sword, 1, new EnchantInstanceData(0)));
            inventory.SortBy(snapshot => snapshot.Definition.Name);
            var changedSlots = new List<int>();
            inventory.SlotChanged += slot => changedSlots.Add(slot.Index);

            var storedData = (EnchantInstanceData)inventory.Get(new InventorySlot(0)).Value.InstanceData;
            storedData.Level = 2;

            CollectionAssert.AreEqual(new[] { 0 }, changedSlots);
        }

        [Test]
        public void InventoryChanged_AddToEmptySlot_ReportsAdded()
        {
            var inventory = _context.CreateInventory(2);
            var changes = new List<InventoryChange>();
            inventory.InventoryChanged += change => changes.Add(change);

            inventory.AddToSlot(new InventorySlot(1), ItemTestContext.CreateSnapshot(_potion, 3));

            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(InventoryChangeKind.Added, changes[0].Kind);
            Assert.AreEqual(1, changes[0].Slot.Index);
            Assert.AreEqual(3, changes[0].Item.Value.Amount);
        }

        [Test]
        public void InventoryChanged_AddToExistingStack_ReportsUpdatedWithNewAmount()
        {
            var inventory = _context.CreateInventory(2);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 3));
            var changes = new List<InventoryChange>();
            inventory.InventoryChanged += change => changes.Add(change);

            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 2));

            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(InventoryChangeKind.Updated, changes[0].Kind);
            Assert.AreEqual(5, changes[0].Item.Value.Amount);
        }

        [Test]
        public void InventoryChanged_RemoveWholeStack_ReportsRemoved()
        {
            var inventory = _context.CreateInventory(2);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 3));
            var changes = new List<InventoryChange>();
            inventory.InventoryChanged += change => changes.Add(change);

            inventory.RemoveFromSlot(new InventorySlot(0), 3);

            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(InventoryChangeKind.Removed, changes[0].Kind);
            Assert.AreEqual(0, changes[0].Slot.Index);
        }

        [Test]
        public void InventoryChanged_Swap_ReportsReplacedForBothSlots()
        {
            var inventory = _context.CreateInventory(2);
            inventory.AddToSlot(new InventorySlot(0), ItemTestContext.CreateSnapshot(_potion, 3));
            var changes = new List<InventoryChange>();
            inventory.InventoryChanged += change => changes.Add(change);

            inventory.Swap(new InventorySlot(0), new InventorySlot(1));

            CollectionAssert.AreEqual(new[] { 0, 1 }, changes.Select(change => change.Slot.Index));
            Assert.IsTrue(changes.All(change => change.Kind == InventoryChangeKind.Replaced));
            Assert.IsNull(changes[0].Item);
            Assert.AreEqual(3, changes[1].Item.Value.Amount);
        }

        [Test]
        public void Changed_AddIntoFullInventory_IsNotRaised()
        {
            var inventory = _context.CreateInventory(1);
            inventory.Add(ItemTestContext.CreateSnapshot(_sword, 1));
            int changedCount = 0;
            inventory.Changed += () => changedCount++;

            inventory.Add(ItemTestContext.CreateSnapshot(_potion, 1));

            Assert.AreEqual(0, changedCount);
        }

        private static int GetAmount(InventoryModel inventory, int index)
        {
            var snapshot = inventory.Get(new InventorySlot(index));
            return snapshot?.Amount ?? 0;
        }

        private static int[] GetAmounts(InventoryModel inventory)
        {
            return inventory.Enumerate().Select(entry => entry.Snapshot?.Amount ?? 0).ToArray();
        }
    }
}
