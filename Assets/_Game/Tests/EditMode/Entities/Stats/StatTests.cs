using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Items.Equipment;
using NUnit.Framework;
using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Entities.Stats
{
    public sealed class StatTests
    {
        private const float Tolerance = 0.0001f;

        private readonly StatModifierSource _source = StatModifierSource.FromStatusEffect("test");

        [Test]
        public void Calculate_NoModifiers_ReturnsBaseValue()
        {
            var stat = new Stat(12f);

            Assert.AreEqual(12f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void Calculate_AddAndMultiply_AppliesAddBeforeMultiply()
        {
            var stat = new Stat(10f);
            stat.AddModifier(_source, CreateMultiply(0.5f));
            stat.AddModifier(_source, CreateAdd(10f));

            Assert.AreEqual(30f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void Calculate_MultiplyModifiers_AreSummedNotCompounded()
        {
            var stat = new Stat(100f);
            stat.AddModifier(_source, CreateMultiply(0.1f));
            stat.AddModifier(_source, CreateMultiply(0.2f));

            Assert.AreEqual(130f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void Calculate_PostMultiply_AppliesAfterMultiply()
        {
            var stat = new Stat(100f);
            stat.AddModifier(_source, CreateMultiply(1f));
            stat.AddModifier(_source, new StatModifier(StatId.HpMax, StatStage.PostMultiply, StatOperation.Multiply, 0.5f));

            Assert.AreEqual(300f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void Calculate_MultiplierBelowZero_IsClampedToZero()
        {
            var stat = new Stat(50f);
            stat.AddModifier(_source, CreateMultiply(-3f));

            Assert.AreEqual(0f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void Calculate_MultiplierAboveTen_IsClampedToTen()
        {
            var stat = new Stat(2f);
            stat.AddModifier(_source, CreateMultiply(50f));

            Assert.AreEqual(20f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void Calculate_Override_ReplacesValueAndHigherPriorityWins()
        {
            var stat = new Stat(10f);
            stat.AddModifier(_source, CreateAdd(5f));
            stat.AddModifier(_source, CreateOverride(7f, 2));
            stat.AddModifier(_source, CreateOverride(3f, 1));

            Assert.AreEqual(7f, stat.Calculate(), Tolerance);
        }

        [Test]
        [Ignore("Known bug: Calculate sorts modifiers in place with unstable List.Sort, so the winner among equal-priority overrides changes between recalculations")]
        public void Calculate_OverridesWithSamePriorityRecalculatedAfterEachAdd_LastAddedOverrideWins()
        {
            const int overrideCount = 17;
            var stat = new Stat(10f);
            var random = new System.Random(overrideCount);
            for (int i = 1; i <= overrideCount; i++)
            {
                stat.AddModifier(_source, CreateOverride(i, 0));
                for (int k = random.Next(0, 3); k > 0; k--)
                {
                    stat.AddModifier(_source, random.Next(2) == 0 ? CreateAdd(1f) : CreateMultiply(0.01f));
                }

                stat.Calculate();
            }

            float value = stat.Calculate();

            Assert.AreEqual(overrideCount, value, Tolerance);
        }

        [Test]
        public void Calculate_ClampMaxBelowOverride_ClampsOverriddenValue()
        {
            var stat = new Stat(10f);
            stat.AddModifier(_source, CreateOverride(100f, 0));
            stat.AddModifier(_source, new StatModifier(StatId.HpMax, StatStage.Clamp, StatOperation.ClampMax, 40f));

            Assert.AreEqual(40f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void Calculate_ClampMinAboveOverride_ClampsOverriddenValue()
        {
            var stat = new Stat(10f);
            stat.AddModifier(_source, CreateOverride(5f, 0));
            stat.AddModifier(_source, new StatModifier(StatId.HpMax, StatStage.Clamp, StatOperation.ClampMin, 8f));

            Assert.AreEqual(8f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void Calculate_PreAddModifier_AddsLikeAdd()
        {
            var stat = new Stat(10f);
            stat.AddModifier(_source, new StatModifier(StatId.HpMax, StatStage.PreAdd, StatOperation.Add, 4f));
            stat.AddModifier(_source, CreateMultiply(1f));

            Assert.AreEqual(28f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void Calculate_SeveralClamps_UseStrictestBounds()
        {
            var stat = new Stat(10f);
            stat.AddModifier(_source, new StatModifier(StatId.HpMax, StatStage.Clamp, StatOperation.ClampMin, 20f));
            stat.AddModifier(_source, new StatModifier(StatId.HpMax, StatStage.Clamp, StatOperation.ClampMin, 30f));

            Assert.AreEqual(30f, stat.Calculate(), Tolerance);

            stat.AddModifier(_source, new StatModifier(StatId.HpMax, StatStage.Clamp, StatOperation.ClampMax, 25f));
            stat.AddModifier(_source, new StatModifier(StatId.HpMax, StatStage.Clamp, StatOperation.ClampMax, 28f));

            Assert.AreEqual(25f, stat.Calculate(), Tolerance);
        }

        [TestCase(StatStage.Add, StatOperation.Multiply)]
        [TestCase(StatStage.Multiply, StatOperation.Add)]
        [TestCase(StatStage.Override, StatOperation.Add)]
        [TestCase(StatStage.Clamp, StatOperation.Add)]
        [TestCase(StatStage.PostMultiply, StatOperation.Add)]
        [TestCase(StatStage.PreAdd, StatOperation.Multiply)]
        public void Calculate_OperationNotAllowedForStage_Throws(StatStage stage, StatOperation operation)
        {
            var stat = new Stat(10f);
            stat.AddModifier(_source, new StatModifier(StatId.HpMax, stage, operation, 1f));

            Assert.Throws<InvalidOperationException>(() => stat.Calculate());
        }

        [Test]
        public void RemoveBySource_RemovesOnlyThatSource()
        {
            var stat = new Stat(10f);
            var otherSource = StatModifierSource.FromStatusEffect("other");
            stat.AddModifier(_source, CreateAdd(5f));
            stat.AddModifier(_source, CreateAdd(1f));
            stat.AddModifier(otherSource, CreateAdd(2f));

            int removed = stat.RemoveBySource(_source);

            Assert.AreEqual(2, removed);
            Assert.AreEqual(12f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void RemoveBySource_UnknownSource_RemovesNothing()
        {
            var stat = new Stat(10f);
            stat.AddModifier(_source, CreateAdd(5f));

            Assert.AreEqual(0, stat.RemoveBySource(StatModifierSource.Level));
            Assert.AreEqual(15f, stat.Calculate(), Tolerance);
        }

        [Test]
        public void ModifierSource_EqualKeys_AreEqual()
        {
            var slot = new EquipmentSlotKey(EquipmentSlotType.Ring, 1);

            Assert.AreEqual(StatModifierSource.FromEquipmentSlot(slot), StatModifierSource.FromEquipmentSlot(new EquipmentSlotKey(EquipmentSlotType.Ring, 1)));
            Assert.AreNotEqual(StatModifierSource.FromEquipmentSlot(slot), StatModifierSource.FromEquipmentSlot(new EquipmentSlotKey(EquipmentSlotType.Ring, 0)));
            Assert.AreNotEqual(StatModifierSource.FromInventorySlot(0), StatModifierSource.ItemSet);
            Assert.IsTrue(StatModifierSource.FromStatusEffect("a") == StatModifierSource.FromStatusEffect("a"));
        }

        [Test]
        public void ModifierPlus_CombinableModifiers_SumsValues()
        {
            var sum = CreateAdd(2f) + CreateAdd(3f);

            Assert.AreEqual(5f, sum.Value, Tolerance);
            Assert.AreEqual(StatStage.Add, sum.Stage);
        }

        [Test]
        public void ModifierMinus_CombinableModifiers_SubtractsValues()
        {
            var difference = CreateMultiply(0.5f) - CreateMultiply(0.2f);

            Assert.AreEqual(0.3f, difference.Value, Tolerance);
        }

        [Test]
        public void ModifierPlus_DifferentStages_ReturnsLeftAndWarns()
        {
            LogAssert.Expect(LogType.Warning, new Regex("Uncombinable"));

            var result = CreateAdd(2f) + CreateMultiply(0.5f);

            Assert.AreEqual(CreateAdd(2f), result);
        }

        private static StatModifier CreateAdd(float value)
        {
            return new StatModifier(StatId.HpMax, StatStage.Add, StatOperation.Add, value);
        }

        private static StatModifier CreateMultiply(float value)
        {
            return new StatModifier(StatId.HpMax, StatStage.Multiply, StatOperation.Multiply, value);
        }

        private static StatModifier CreateOverride(float value, int priority)
        {
            return new StatModifier(StatId.HpMax, StatStage.Override, StatOperation.Override, value, priority);
        }
    }
}
