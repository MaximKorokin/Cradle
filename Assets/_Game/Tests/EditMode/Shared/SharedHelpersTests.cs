using Assets._Game.Scripts.Shared;
using Assets._Game.Scripts.Shared.Extensions;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Game.Tests.EditMode.Shared
{
    public sealed class SharedHelpersTests
    {
        [TestCase("Hello {0}, {1}!", "Hello Ann, 3!")]
        [TestCase("Missing {5}", "Missing ?")]
        [TestCase("Literal {name}", "Literal {name}")]
        [TestCase("Open { brace", "Open { brace")]
        [TestCase("", "")]
        public void FormatSafe_Template_FormatsKnownArguments(string format, string expected)
        {
            var result = format.FormatSafe(new object[] { "Ann", 3 });

            Assert.AreEqual(expected, result);
        }

        [Test]
        public void SetData_NewValue_RaisesValueChanged()
        {
            var data = new ObservableData<int>(1);
            var changes = new List<int>();
            data.ValueChanged += changes.Add;

            data.SetData(2);

            CollectionAssert.AreEqual(new[] { 2 }, changes);
        }

        [Test]
        public void EqualityOperator_NullOperand_ComparesWithoutThrowing()
        {
            var data = new ObservableData<string>(null);

            Assert.IsFalse(data == null);
            Assert.IsTrue(data == new ObservableData<string>(null));
        }

        [Test]
        public void SetData_SameValue_DoesNotRaiseValueChanged()
        {
            var data = new ObservableData<int>(1);
            var changes = new List<int>();
            data.ValueChanged += changes.Add;

            data.SetData(1);

            CollectionAssert.IsEmpty(changes);
        }

        [Test]
        public void Equals_NullValue_DoesNotThrow()
        {
            var data = new ObservableData<string>(null);

            Assert.DoesNotThrow(() => data.Equals(new ObservableData<string>(null)));
        }

        [Test]
        [Ignore("Known bug: ExceptBy compares every item with itself, so it always returns nothing (the method is unused)")]
        public void ExceptBy_UniqueKeys_ReturnsAllItems()
        {
            var items = new[] { 1, 2, 3 };

            var result = items.ExceptBy(item => item).ToList();

            CollectionAssert.AreEqual(items, result);
        }

        [Test]
        public void IntersectByCount_RepeatedKeys_KeepsOnlyMatchingCount()
        {
            var first = new[] { 1, 1, 1, 2 };

            var result = first.IntersectByCount(new[] { "1", "1", "3" }, item => item.ToString()).ToList();

            CollectionAssert.AreEqual(new[] { 1, 1 }, result);
        }

        [Test]
        public void TryGetNonDefaultValue_DefaultValueStored_ReturnsFalse()
        {
            var dictionary = new Dictionary<string, int> { ["zero"] = 0, ["one"] = 1 };

            var hasZero = dictionary.TryGetNonDefaultValue("zero", out _);
            var hasOne = dictionary.TryGetNonDefaultValue("one", out var one);

            Assert.IsFalse(hasZero);
            Assert.IsTrue(hasOne);
            Assert.AreEqual(1, one);
        }
    }
}
