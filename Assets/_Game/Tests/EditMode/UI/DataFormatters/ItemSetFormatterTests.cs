using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.ItemSets;
using Assets._Game.Scripts.UI.DataFormatters;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.UI.DataFormatters
{
    public sealed class ItemSetFormatterTests
    {
        private ItemTestContext _items;
        private ItemDefinition _helmet;
        private ItemDefinition _armor;
        private ItemSetDefinition _set;
        private ItemSetFormatter _formatter;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestContext();
            _helmet = _items.CreateEquipment("Helmet", EquipmentSlotType.Helmet);
            _armor = _items.CreateEquipment("Armor", EquipmentSlotType.Armor);

            _set = ScriptableObject.CreateInstance<ItemSetDefinition>();
            ItemTestContext.SetField(_set, "_setItems", new[] { null, _helmet, _armor });
            ItemTestContext.SetField(_set, "_bonuses", new[] { new ItemSetBonus(2) });

            var catalog = new ItemSetDefinitionCatalog();
            ItemTestContext.SetField(catalog, "_itemToSetsCache", new Dictionary<string, ItemSetDefinition>
            {
                { _helmet.Id, _set },
                { _armor.Id, _set },
            });
            _formatter = new ItemSetFormatter(new StatModifiersFormatter(), catalog);
        }

        [TearDown]
        public void TearDown()
        {
            _items.Dispose();
            Object.DestroyImmediate(_set);
        }

        [Test]
        public void FormatData_SetWithMissingItem_ListsOnlyPresentItems()
        {
            var equipment = _items.CreateEquipmentModel(EquipmentSlotType.Helmet, EquipmentSlotType.Armor);
            equipment.AddToSlot(new EquipmentSlotKey(EquipmentSlotType.Helmet, 0), ItemTestContext.CreateSnapshot(_helmet, 1));

            var data = _formatter.FormatData((_helmet, equipment));

            CollectionAssert.AreEqual(new[] { "Helmet", "Armor" }, data.Items.Select(item => item.Name));
            CollectionAssert.AreEqual(new[] { true, false }, data.Items.Select(item => item.IsEquipped));
        }
    }
}
