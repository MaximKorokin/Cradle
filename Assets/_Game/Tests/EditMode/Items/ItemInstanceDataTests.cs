using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Traits;
using NUnit.Framework;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Items
{
    public sealed class ItemInstanceDataTests
    {
        private ItemTestContext _context;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemTestContext();
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void Create_ItemWithoutTraits_ReturnsEmptyInstanceData()
        {
            var stone = _context.CreateItem("Stone", 10);

            var instanceData = _context.InstanceDataFactory.Create(stone.Id);

            Assert.IsInstanceOf<EmptyInstanceData>(instanceData);
        }

        [Test]
        public void Create_UsableAndEnchantableItem_ReturnsCompositeWithCooldownAndEnchant()
        {
            var usableTrait = new UsableTrait();
            ItemTestContext.SetAutoProperty(usableTrait, nameof(UsableTrait.Cooldown), 2f);
            var item = _context.CreateItem("Wand", 1, usableTrait, new EnchantableTrait());

            var instanceData = _context.InstanceDataFactory.Create(item.Id);

            Assert.IsInstanceOf<CompositeInstanceData>(instanceData);
            Assert.IsTrue(instanceData.TryGet<CooldownInstanceData>(out var cooldownData));
            Assert.AreEqual(2f, cooldownData.CooldownCounter.Cooldown);
            Assert.IsTrue(instanceData.TryGet<EnchantInstanceData>(out var enchantData));
            Assert.AreEqual(0, enchantData.Level);
        }

        [Test]
        public void Create_UnknownDefinitionId_ReturnsNullAndLogsError()
        {
            LogAssert.Expect(LogType.Error, new Regex("not found"));

            var instanceData = _context.InstanceDataFactory.Create("missing-id");

            Assert.IsNull(instanceData);
        }

        [Test]
        public void GetStackingKey_DifferentEnchantLevels_Differ()
        {
            Assert.AreNotEqual(new EnchantInstanceData(1).GetStackingKey(), new EnchantInstanceData(2).GetStackingKey());
            Assert.AreEqual(new EnchantInstanceData(3).GetStackingKey(), new EnchantInstanceData(3).GetStackingKey());
        }

        [Test]
        public void GetStackingKey_CompositeChildOrder_IsIgnored()
        {
            var first = new CompositeInstanceData(new IItemInstanceData[] { new EnchantInstanceData(1), new CooldownInstanceData(1f) });
            var second = new CompositeInstanceData(new IItemInstanceData[] { new CooldownInstanceData(1f), new EnchantInstanceData(1) });

            Assert.AreEqual(first.GetStackingKey(), second.GetStackingKey());
        }

        [Test]
        public void Clone_EnchantDataChangedOnClone_OriginalUnchanged()
        {
            var original = new EnchantInstanceData(1);
            var clone = (EnchantInstanceData)original.Clone();

            clone.Level = 4;

            Assert.AreEqual(1, original.Level);
        }

        [Test]
        [Ignore("Known bug: CompositeInstanceData.Clone shares child instances with the original")]
        public void Clone_CompositeChildChangedOnClone_OriginalUnchanged()
        {
            IItemInstanceData original = new CompositeInstanceData(new IItemInstanceData[] { new EnchantInstanceData(1) });
            var clone = original.Clone();

            Assert.IsTrue(clone.TryGet<EnchantInstanceData>(out var clonedEnchant));
            clonedEnchant.Level = 4;

            Assert.IsTrue(original.TryGet<EnchantInstanceData>(out var originalEnchant));
            Assert.AreEqual(1, originalEnchant.Level);
        }

        [Test]
        public void Changed_CompositeChildChanged_IsRaised()
        {
            var enchant = new EnchantInstanceData(0);
            var composite = new CompositeInstanceData(new IItemInstanceData[] { enchant });
            int raisedCount = 0;
            composite.Changed += _ => raisedCount++;

            enchant.Level = 1;

            Assert.AreEqual(1, raisedCount);
        }
    }
}
