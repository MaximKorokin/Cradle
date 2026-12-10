using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.ItemSets;
using NUnit.Framework;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Items.ItemSets
{
    public sealed class ItemSetDefinitionTests
    {
        private ItemTestContext _items;
        private ItemDefinition _helmet;
        private ItemDefinition _armor;
        private ItemDefinition _ring;
        private ItemDefinition _stick;
        private ItemSetDefinition _set;
        private ItemSetDefinition _otherSet;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestContext();
            _helmet = _items.CreateItem("Helmet", 1);
            _armor = _items.CreateItem("Armor", 1);
            _ring = _items.CreateItem("Ring", 1);
            _stick = _items.CreateItem("Stick", 1);
            _set = CreateSet(new[] { _helmet, _armor, _ring }, 2, 3);
        }

        [TearDown]
        public void TearDown()
        {
            _items.Dispose();
            Object.DestroyImmediate(_set);
            if (_otherSet != null)
            {
                Object.DestroyImmediate(_otherSet);
                _otherSet = null;
            }
        }

        [TestCase(0, new int[0])]
        [TestCase(1, new int[0])]
        [TestCase(2, new[] { 2 })]
        [TestCase(3, new[] { 2, 3 })]
        [TestCase(10, new[] { 2, 3 })]
        public void GetBonuses_ItemCount_ReturnsReachedThresholds(int itemCount, int[] expectedThresholds)
        {
            var bonuses = _set.GetBonuses(itemCount);

            CollectionAssert.AreEqual(expectedThresholds, bonuses.Select(b => b.RequiredItemCount));
        }

        [Test]
        public void GetItemsBonuses_TwoSetItemsAndOtherItems_CountsOnlySetItems()
        {
            var items = new[] { Stack(_helmet), Stack(_stick), Stack(_armor) };

            var bonuses = _set.GetItemsBonuses(items);

            CollectionAssert.AreEqual(new[] { 2 }, bonuses.Select(b => b.RequiredItemCount));
        }

        [Test]
        public void GetItemsBonuses_NoItems_ReturnsNothing()
        {
            var bonuses = _set.GetItemsBonuses(new ItemStackSnapshot[0]);

            CollectionAssert.IsEmpty(bonuses);
        }

        [Test]
        [Ignore("Known bug (possibly intended): GetItemsBonuses counts copies of one set item, so two identical set rings give the two-piece bonus")]
        public void GetItemsBonuses_TwoCopiesOfOneItem_CountAsOnePiece()
        {
            var items = new[] { Stack(_ring), Stack(_ring) };

            var bonuses = _set.GetItemsBonuses(items);

            CollectionAssert.IsEmpty(bonuses);
        }

        [Test]
        [Ignore("Known bug: a missing item in the set list makes GetItemsBonuses throw NullReferenceException, while the set catalog skips such entries")]
        public void GetItemsBonuses_SetWithMissingItem_IgnoresMissingEntry()
        {
            _otherSet = CreateSet(new[] { null, _helmet, _armor }, 2);
            var items = new[] { Stack(_helmet), Stack(_armor) };

            var bonuses = _otherSet.GetItemsBonuses(items).ToList();

            Assert.AreEqual(1, bonuses.Count);
        }

        private static ItemStackSnapshot Stack(ItemDefinition definition)
        {
            return ItemTestContext.CreateSnapshot(definition, 1);
        }

        private static ItemSetDefinition CreateSet(ItemDefinition[] items, params int[] thresholds)
        {
            var set = ScriptableObject.CreateInstance<ItemSetDefinition>();
            SetField(set, "_setItems", items);
            SetField(set, "_bonuses", thresholds.Select(t => new ItemSetBonus(t)).ToArray());
            return set;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(target, value);
        }
    }
}
