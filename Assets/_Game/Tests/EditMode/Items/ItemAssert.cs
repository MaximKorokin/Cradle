using Assets._Game.Scripts.Items;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Items
{
    public static class ItemAssert
    {
        public static void Stack(ItemStackSnapshot? actual, ItemDefinition expectedDefinition, int expectedAmount)
        {
            Assert.IsTrue(actual.HasValue, $"Expected {expectedAmount} x {expectedDefinition.Name}, but the slot is empty");
            Assert.AreEqual(expectedDefinition, actual.Value.Definition);
            Assert.AreEqual(expectedAmount, actual.Value.Amount);
        }
    }
}
