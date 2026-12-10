using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Items.Enchanting;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.Traits;
using NUnit.Framework;
using System;
using System.Reflection;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Assets._Game.Tests.EditMode.Items.Commands
{
    public sealed class EnchantCommandTests
    {
        private const int MaxLevel = 3;

        private ItemCommandTestContext _context;
        private ItemEnchantingDefinition _enchanting;
        private ItemDefinition _scroll;
        private ItemDefinition _stone;
        private ItemDefinition _sword;
        private ItemDefinition _shield;
        private Random.State _randomState;

        [SetUp]
        public void SetUp()
        {
            _randomState = Random.state;
            Random.InitState(1);
            _context = new ItemCommandTestContext(inventoryCapacity: 3);
            _scroll = _context.Items.CreateItem("Scroll", 10);
            _stone = _context.Items.CreateItem("Stone", 10);
            _enchanting = ScriptableObject.CreateInstance<ItemEnchantingDefinition>();
            SetField(_enchanting, "_levels", new EnchantLevelDefinition[MaxLevel]);
            _sword = _context.Items.CreateItem("Sword", 1, CreateEnchantableTrait(_enchanting));
            _shield = _context.Items.CreateItem("Shield", 1);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
            Object.DestroyImmediate(_enchanting);
            Random.state = _randomState;
        }

        [Test]
        public void Enchant_SuccessfulRoll_RaisesLevelAndConsumesScroll()
        {
            SetMethod(successChance: 1f, EnchantFailureType.None);
            PutItems(swordLevel: 0, scrolls: 2);

            var result = _context.Handler.Handle(EnchantCommand());

            Assert.IsTrue(result);
            Assert.AreEqual(1, SwordLevel());
            Assert.AreEqual(1, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
        }

        [TestCase(EnchantFailureType.None, 2)]
        [TestCase(EnchantFailureType.Downgrade, 1)]
        [TestCase(EnchantFailureType.Reset, 0)]
        public void Enchant_FailedRoll_AppliesFailureRule(EnchantFailureType failure, int expectedLevel)
        {
            SetMethod(successChance: 0f, failure);
            PutItems(swordLevel: 2, scrolls: 1);

            var result = _context.Handler.Handle(EnchantCommand());

            Assert.IsTrue(result);
            Assert.AreEqual(expectedLevel, SwordLevel());
            Assert.IsNull(_context.Inventory.Get(new InventorySlot(0)));
        }

        [Test]
        public void Enchant_FailedRollWithDowngradeAtZero_StaysAtZero()
        {
            SetMethod(successChance: 0f, EnchantFailureType.Downgrade);
            PutItems(swordLevel: 0, scrolls: 1);

            _context.Handler.Handle(EnchantCommand());

            Assert.AreEqual(0, SwordLevel());
        }

        [Test]
        public void Enchant_FailedRollWithDestroy_RemovesItem()
        {
            SetMethod(successChance: 0f, EnchantFailureType.Destroy);
            PutItems(swordLevel: 1, scrolls: 1);

            _context.Handler.Handle(EnchantCommand());

            Assert.IsNull(_context.Inventory.Get(new InventorySlot(1)));
        }

        [Test]
        public void Enchant_MaxLevel_ReturnsFalseAndKeepsScroll()
        {
            SetMethod(successChance: 1f, EnchantFailureType.None);
            PutItems(swordLevel: MaxLevel, scrolls: 1);

            var result = _context.Handler.Handle(EnchantCommand());

            Assert.IsFalse(result);
            Assert.AreEqual(MaxLevel, SwordLevel());
            Assert.IsNotNull(_context.Inventory.Get(new InventorySlot(0)));
        }

        [Test]
        public void Enchant_ItemNotUsedByAnyMethod_ReturnsFalseAndKeepsItem()
        {
            SetMethod(successChance: 1f, EnchantFailureType.None);
            PutItems(swordLevel: 0, scrolls: 0);
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_stone, 1));

            var result = _context.Handler.Handle(EnchantCommand());

            Assert.IsFalse(result);
            Assert.AreEqual(0, SwordLevel());
            Assert.IsNotNull(_context.Inventory.Get(new InventorySlot(0)));
        }

        [Test]
        public void Enchant_NotEnchantableItem_ReturnsFalse()
        {
            SetMethod(successChance: 1f, EnchantFailureType.None);
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_scroll, 1));
            _context.Inventory.AddToSlot(new InventorySlot(1), _context.CreateStack(_shield, 1));

            var result = _context.Handler.Handle(EnchantCommand());

            Assert.IsFalse(result);
            Assert.IsNotNull(_context.Inventory.Get(new InventorySlot(0)));
        }

        [Test]
        public void Enchant_EmptyScrollSlot_ReturnsFalse()
        {
            SetMethod(successChance: 1f, EnchantFailureType.None);
            PutItems(swordLevel: 0, scrolls: 0);

            var result = _context.Handler.Handle(EnchantCommand());

            Assert.IsFalse(result);
            Assert.AreEqual(0, SwordLevel());
        }

        private void PutItems(int swordLevel, int scrolls)
        {
            if (scrolls > 0)
            {
                _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_scroll, scrolls));
            }

            _context.Inventory.AddToSlot(new InventorySlot(1), _context.CreateStack(_sword, 1));
            _context.Inventory.Get(new InventorySlot(1)).Value.InstanceData.TryGet<EnchantInstanceData>(out var enchant);
            enchant.Level = swordLevel;
        }

        private int SwordLevel()
        {
            _context.Inventory.Get(new InventorySlot(1)).Value.InstanceData.TryGet<EnchantInstanceData>(out var enchant);
            return enchant.Level;
        }

        private EnchantItemCommand EnchantCommand()
        {
            return new EnchantItemCommand(new ItemStackPath(_context.InventoryPath, 0), new ItemStackPath(_context.InventoryPath, 1));
        }

        private void SetMethod(float successChance, EnchantFailureType failure)
        {
            var rules = new EnchantLevelRuleDefinition[MaxLevel];
            for (int i = 0; i < rules.Length; i++)
            {
                var failureDefinition = new EnchantFailureDefinition();
                ItemTestContext.SetAutoProperty(failureDefinition, nameof(EnchantFailureDefinition.Type), failure);
                rules[i] = new EnchantLevelRuleDefinition();
                ItemTestContext.SetAutoProperty(rules[i], nameof(EnchantLevelRuleDefinition.SuccessChance), successChance);
                ItemTestContext.SetAutoProperty(rules[i], nameof(EnchantLevelRuleDefinition.Failure), failureDefinition);
            }

            var method = new EnchantMethodDefinition();
            ItemTestContext.SetAutoProperty(method, nameof(EnchantMethodDefinition.Item), _scroll);
            SetField(method, "_rules", rules);
            SetField(_enchanting, "_methods", new[] { method });
        }

        private static EnchantableTrait CreateEnchantableTrait(ItemEnchantingDefinition enchanting)
        {
            var trait = new EnchantableTrait();
            ItemTestContext.SetAutoProperty(trait, nameof(EnchantableTrait.ItemEnchantingDefinition), enchanting);
            return trait;
        }

        private static void SetField(object target, string fieldName, object value)
        {
            var field = target.GetType().GetField(fieldName, BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new MissingFieldException(target.GetType().Name, fieldName);
            field.SetValue(target, value);
        }
    }
}
