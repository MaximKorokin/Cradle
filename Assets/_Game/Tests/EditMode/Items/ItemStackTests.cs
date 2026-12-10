using Assets._Game.Scripts.Items;
using NUnit.Framework;
using System;

namespace Assets._Game.Tests.EditMode.Items
{
    public sealed class ItemStackTests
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
        public void AddUpTo_AmountFits_AddsEverything()
        {
            var stack = new ItemStack(_potion, null, 3);

            int added = stack.AddUpTo(4);

            Assert.AreEqual(4, added);
            Assert.AreEqual(7, stack.Amount);
        }

        [Test]
        public void AddUpTo_AmountExceedsSpace_AddsOnlyUpToMaxAmount()
        {
            var stack = new ItemStack(_potion, null, 8);

            int added = stack.AddUpTo(5);

            Assert.AreEqual(2, added);
            Assert.AreEqual(10, stack.Amount);
        }

        [Test]
        public void AddUpTo_StackIsFull_AddsNothing()
        {
            var stack = new ItemStack(_potion, null, 10);

            int added = stack.AddUpTo(1);

            Assert.AreEqual(0, added);
            Assert.AreEqual(10, stack.Amount);
        }

        [TestCase(0)]
        [TestCase(-3)]
        public void AddUpTo_NonPositiveAmount_AddsNothing(int amount)
        {
            var stack = new ItemStack(_potion, null, 5);

            int added = stack.AddUpTo(amount);

            Assert.AreEqual(0, added);
            Assert.AreEqual(5, stack.Amount);
        }

        [Test]
        public void RemoveUpTo_AmountExceedsStack_RemovesWholeStack()
        {
            var stack = new ItemStack(_potion, null, 4);

            int removed = stack.RemoveUpTo(10);

            Assert.AreEqual(4, removed);
            Assert.AreEqual(0, stack.Amount);
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void RemoveUpTo_NonPositiveAmount_RemovesNothing(int amount)
        {
            var stack = new ItemStack(_potion, null, 4);

            int removed = stack.RemoveUpTo(amount);

            Assert.AreEqual(0, removed);
            Assert.AreEqual(4, stack.Amount);
        }

        [Test]
        public void SetAmount_NegativeAmount_Throws()
        {
            var stack = new ItemStack(_potion, null, 4);

            Assert.Throws<InvalidOperationException>(() => stack.SetAmount(-1));
        }

        [Test]
        public void SetAmount_AboveMaxAmount_Throws()
        {
            var stack = new ItemStack(_potion, null, 4);

            Assert.Throws<InvalidOperationException>(() => stack.SetAmount(11));
        }

        [Test]
        public void SetAmount_UniqueItemAboveOne_Throws()
        {
            var stack = new ItemStack(_sword, null, 1);

            Assert.Throws<InvalidOperationException>(() => stack.SetAmount(2));
        }

        [Test]
        public void SetAmount_WithinLimits_SetsAmount()
        {
            var stack = new ItemStack(_potion, null, 4);

            stack.SetAmount(10);

            Assert.AreEqual(10, stack.Amount);
        }

        [Test]
        public void Key_EmptyStackingKey_IsNormalizedToNull()
        {
            var stack = new ItemStack(_potion, new EmptyInstanceData(), 1);

            Assert.AreEqual(new ItemKey(_potion.Id, null), stack.Key);
        }

        [Test]
        public void CanStackWith_DifferentEnchantLevels_ReturnsFalse()
        {
            var stack = new ItemStack(_potion, new EnchantInstanceData(1), 1);
            var otherKey = ItemKey.From(_potion, new EnchantInstanceData(2));

            Assert.IsFalse(stack.CanStackWith(otherKey));
        }

        [Test]
        public void CanStackWith_SameDefinitionAndStackingKey_ReturnsTrue()
        {
            var stack = new ItemStack(_potion, new EnchantInstanceData(2), 1);
            var otherKey = ItemKey.From(_potion, new EnchantInstanceData(2));

            Assert.IsTrue(stack.CanStackWith(otherKey));
        }

        [Test]
        public void CanStackWith_DifferentDefinition_ReturnsFalse()
        {
            var stack = new ItemStack(_potion, null, 1);

            Assert.IsFalse(stack.CanStackWith(ItemKey.From(_sword, null)));
        }

        [Test]
        public void InstanceDataChanged_InstanceDataReplaced_StopsListeningToOldData()
        {
            var oldData = new EnchantInstanceData(0);
            var stack = new ItemStack(_potion, oldData, 1);
            stack.InstanceData = new EnchantInstanceData(5);
            int raisedCount = 0;
            stack.InstanceDataChanged += _ => raisedCount++;

            oldData.Level = 3;

            Assert.AreEqual(0, raisedCount);
        }

        [Test]
        public void InstanceDataChanged_CurrentDataChanged_IsRaised()
        {
            var data = new EnchantInstanceData(0);
            var stack = new ItemStack(_potion, data, 1);
            int raisedCount = 0;
            stack.InstanceDataChanged += _ => raisedCount++;

            data.Level = 1;

            Assert.AreEqual(1, raisedCount);
        }
    }
}
