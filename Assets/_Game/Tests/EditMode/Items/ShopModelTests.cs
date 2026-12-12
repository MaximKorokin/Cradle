using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.Shop;
using Assets._Game.Scripts.Items.Traits;
using NUnit.Framework;
using System;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Items
{
    public sealed class ShopModelTests
    {
        private ItemTestContext _context;
        private ItemDefinition _potion;
        private ItemDefinition _sword;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemTestContext();
            _potion = _context.CreateItem("Potion", 10);
            _sword = _context.CreateItem("Sword", 1);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void Constructor_InitialItems_AreInfiniteAndSkipNulls()
        {
            var shop = _context.CreateShop(_potion, null, _sword);

            Assert.AreEqual(2, shop.Capacity);
            Assert.IsTrue(shop.IsInfinite(new ShopSlot(0)));
            Assert.IsTrue(shop.IsInfinite(new ShopSlot(1)));
        }

        [Test]
        public void RemoveFromSlot_InfiniteItem_KeepsStockAtMaxAmount()
        {
            var shop = _context.CreateShop(_potion);

            var removed = shop.RemoveFromSlot(new ShopSlot(0), 25);

            Assert.AreEqual(10, removed);
            Assert.AreEqual(10, shop.Get(new ShopSlot(0)).Value.Amount);
        }

        [Test]
        public void Add_SoldItem_AppendsFiniteSlot()
        {
            var shop = _context.CreateShop(_potion);

            var added = shop.Add(ItemTestContext.CreateSnapshot(_sword, 1));

            Assert.AreEqual(1, added);
            Assert.AreEqual(2, shop.Capacity);
            Assert.IsFalse(shop.IsInfinite(new ShopSlot(1)));
            Assert.AreEqual(_sword, shop.Get(new ShopSlot(1)).Value.Definition);
        }

        [Test]
        public void Add_AmountAboveMaxAmount_DoesNotExceedMaxAmountPerSlot()
        {
            var shop = _context.CreateShop();

            var added = shop.Add(ItemTestContext.CreateSnapshot(_potion, 25));

            Assert.AreEqual(25, added);
            Assert.AreEqual(25, shop.Count(ItemKey.From(_potion, null)));
            Assert.AreEqual(3, shop.Capacity);
            foreach (var (_, snapshot) in shop.Enumerate())
            {
                Assert.LessOrEqual(snapshot.Value.Amount, _potion.MaxAmount);
            }
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Add_NonPositiveAmount_AddsNothing(int amount)
        {
            var shop = _context.CreateShop();

            var added = shop.Add(ItemTestContext.CreateSnapshot(_potion, amount));

            Assert.AreEqual(0, added);
            Assert.AreEqual(0, shop.Capacity);
        }

        [Test]
        public void RemoveFromSlot_LastFiniteUnit_RemovesSlotAndShiftsFollowingSlots()
        {
            var shop = _context.CreateShop();
            shop.Add(ItemTestContext.CreateSnapshot(_sword, 1));
            shop.Add(ItemTestContext.CreateSnapshot(_potion, 3));

            var removed = shop.RemoveFromSlot(new ShopSlot(0), 1);

            Assert.AreEqual(1, removed);
            Assert.AreEqual(1, shop.Capacity);
            Assert.AreEqual(_potion, shop.Get(new ShopSlot(0)).Value.Definition);
        }

        [Test]
        public void RemoveFromSlot_PartialFiniteAmount_KeepsSlot()
        {
            var shop = _context.CreateShop();
            shop.Add(ItemTestContext.CreateSnapshot(_potion, 5));

            var removed = shop.RemoveFromSlot(new ShopSlot(0), 2);

            Assert.AreEqual(2, removed);
            Assert.AreEqual(3, shop.Get(new ShopSlot(0)).Value.Amount);
        }

        [TestCase(-1, 1)]
        [TestCase(5, 1)]
        [TestCase(0, 0)]
        public void RemoveFromSlot_InvalidRequest_RemovesNothing(int index, int amount)
        {
            var shop = _context.CreateShop(_potion);

            Assert.AreEqual(0, shop.RemoveFromSlot(new ShopSlot(index), amount));
        }

        [Test]
        public void Remove_FiniteAndInfiniteSlots_RemovesFiniteFirstAndKeepsInfinite()
        {
            var shop = _context.CreateShop(_potion);
            shop.Add(ItemTestContext.CreateSnapshot(_potion, 4));

            var removed = shop.Remove(ItemKey.From(_potion, null), 6);

            Assert.AreEqual(6, removed);
            Assert.AreEqual(1, shop.Capacity);
            Assert.IsTrue(shop.IsInfinite(new ShopSlot(0)));
        }

        [Test]
        public void AddToSlot_IndexBeyondEnd_ExtendsShop()
        {
            var shop = _context.CreateShop();

            var added = shop.AddToSlot(new ShopSlot(2), ItemTestContext.CreateSnapshot(_sword, 1));

            Assert.AreEqual(1, added);
            Assert.AreEqual(3, shop.Capacity);
            Assert.IsNull(shop.Get(new ShopSlot(0)));
            Assert.AreEqual(_sword, shop.Get(new ShopSlot(2)).Value.Definition);
        }

        [Test]
        public void AddToSlot_OccupiedSlot_AddsNothing()
        {
            var shop = _context.CreateShop();
            shop.Add(ItemTestContext.CreateSnapshot(_potion, 3));

            Assert.AreEqual(0, shop.AddToSlot(new ShopSlot(0), ItemTestContext.CreateSnapshot(_potion, 1)));
            Assert.AreEqual(0, shop.PreviewAddToSlot(new ShopSlot(0), ItemTestContext.CreateSnapshot(_potion, 1)));
        }

        [Test]
        public void AddToSlot_NegativeIndex_AddsNothing()
        {
            var shop = _context.CreateShop();

            var added = shop.AddToSlot(new ShopSlot(-1), ItemTestContext.CreateSnapshot(_potion, 1));

            Assert.AreEqual(0, added);
            Assert.AreEqual(0, shop.Capacity);
        }

        [Test]
        public void PreviewAddToSlot_NegativeIndex_ReturnsZero()
        {
            var shop = _context.CreateShop();

            Assert.AreEqual(0, shop.PreviewAddToSlot(new ShopSlot(-1), ItemTestContext.CreateSnapshot(_potion, 1)));
        }

        [Test]
        public void Clear_FiniteAndInfiniteItems_RemovesOnlyFinite()
        {
            var shop = _context.CreateShop(_potion);
            shop.Add(ItemTestContext.CreateSnapshot(_sword, 1));

            shop.Clear();

            Assert.AreEqual(1, shop.Capacity);
            Assert.IsTrue(shop.IsInfinite(new ShopSlot(0)));
        }

        [Test]
        public void AddToSlot_InfiniteShopItemTwice_CopiesDoNotShareEnchantLevel()
        {
            var enchantableSword = _context.CreateItem("Enchantable sword", 1, new EnchantableTrait());
            var shop = _context.CreateShop(enchantableSword);
            var inventory = _context.CreateInventory(2);
            var shopSlot = new ShopSlot(0);
            inventory.AddToSlot(new InventorySlot(0), shop.Get(shopSlot).Value);
            inventory.AddToSlot(new InventorySlot(1), shop.Get(shopSlot).Value);

            var firstCopy = inventory.Get(new InventorySlot(0)).Value.InstanceData;
            Assert.IsTrue(firstCopy.TryGet<EnchantInstanceData>(out var firstEnchant));
            firstEnchant.Level = 3;

            Assert.IsTrue(inventory.Get(new InventorySlot(1)).Value.InstanceData.TryGet<EnchantInstanceData>(out var secondEnchant));
            Assert.IsTrue(shop.Get(shopSlot).Value.InstanceData.TryGet<EnchantInstanceData>(out var stockEnchant));
            Assert.AreEqual(0, secondEnchant.Level);
            Assert.AreEqual(0, stockEnchant.Level);
        }

        [Test]
        public void Add_NullDefinition_Throws()
        {
            var shop = _context.CreateShop();

            Assert.Throws<ArgumentNullException>(() => shop.Add(ItemTestContext.CreateSnapshot(null, 1)));
        }

        [Test]
        public void ShopChanged_Add_ReportsAdded()
        {
            var shop = _context.CreateShop();
            var changes = new List<ShopChange>();
            shop.ShopChanged += change => changes.Add(change);

            shop.Add(ItemTestContext.CreateSnapshot(_potion, 3));

            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(ShopChangeKind.Added, changes[0].Kind);
            Assert.AreEqual(3, changes[0].Snapshot.Value.Amount);
        }

        [Test]
        public void ShopChanged_PartialRemoveFromSlot_ReportsUpdatedWithRemainingAmount()
        {
            var shop = _context.CreateShop();
            shop.Add(ItemTestContext.CreateSnapshot(_potion, 5));
            var changes = new List<ShopChange>();
            shop.ShopChanged += change => changes.Add(change);

            shop.RemoveFromSlot(new ShopSlot(0), 2);

            Assert.AreEqual(1, changes.Count);
            Assert.AreEqual(ShopChangeKind.Updated, changes[0].Kind);
            Assert.AreEqual(3, changes[0].Snapshot.Value.Amount);
        }

        [Test]
        public void ShopChanged_RemoveLastUnit_ReportsRemovedThenShiftedSlots()
        {
            var shop = _context.CreateShop();
            shop.Add(ItemTestContext.CreateSnapshot(_sword, 1));
            shop.Add(ItemTestContext.CreateSnapshot(_potion, 3));
            var changes = new List<ShopChange>();
            shop.ShopChanged += change => changes.Add(change);

            shop.RemoveFromSlot(new ShopSlot(0), 1);

            Assert.AreEqual(ShopChangeKind.Removed, changes[0].Kind);
            Assert.AreEqual(ShopChangeKind.Updated, changes[1].Kind);
            Assert.AreEqual(_potion, changes[1].Snapshot.Value.Definition);
        }

        [Test]
        public void SlotChanged_RemoveLastUnitFromSlot_IsRaisedOncePerSlot()
        {
            var shop = _context.CreateShop();
            shop.Add(ItemTestContext.CreateSnapshot(_sword, 1));
            shop.Add(ItemTestContext.CreateSnapshot(_potion, 3));
            var changedSlots = new List<int>();
            shop.SlotChanged += slot => changedSlots.Add(slot.Index);

            shop.RemoveFromSlot(new ShopSlot(0), 1);

            CollectionAssert.AreEqual(new[] { 0 }, changedSlots);
        }

        [Test]
        public void SlotChanged_RemoveByKeyEmptiesSlot_IsRaisedOncePerSlot()
        {
            var shop = _context.CreateShop();
            shop.Add(ItemTestContext.CreateSnapshot(_sword, 1));
            shop.Add(ItemTestContext.CreateSnapshot(_potion, 3));
            var changedSlots = new List<int>();
            shop.SlotChanged += slot => changedSlots.Add(slot.Index);

            shop.Remove(ItemKey.From(_sword, null), 1);

            CollectionAssert.AreEqual(new[] { 0 }, changedSlots);
        }

        [Test]
        public void SlotChanged_RemoveLastUnitFromLastSlot_IsRaisedForThatSlot()
        {
            var shop = _context.CreateShop();
            shop.Add(ItemTestContext.CreateSnapshot(_sword, 1));
            shop.Add(ItemTestContext.CreateSnapshot(_potion, 3));
            var changedSlots = new List<int>();
            shop.SlotChanged += slot => changedSlots.Add(slot.Index);

            shop.RemoveFromSlot(new ShopSlot(1), 3);

            CollectionAssert.AreEqual(new[] { 1 }, changedSlots);
        }

        [Test]
        public void SlotChanged_RemoveByKeyEmptiesLastSlot_IsRaisedForThatSlot()
        {
            var shop = _context.CreateShop();
            shop.Add(ItemTestContext.CreateSnapshot(_sword, 1));
            shop.Add(ItemTestContext.CreateSnapshot(_potion, 3));
            var changedSlots = new List<int>();
            shop.SlotChanged += slot => changedSlots.Add(slot.Index);

            shop.Remove(ItemKey.From(_potion, null), 3);

            CollectionAssert.AreEqual(new[] { 1 }, changedSlots);
        }
    }
}
