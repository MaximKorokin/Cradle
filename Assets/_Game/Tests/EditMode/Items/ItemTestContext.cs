using Assets._Game.Scripts.Infrastructure.Persistence.Codecs;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.Shop;
using Assets._Game.Scripts.Items.Traits;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Items
{
    /// <summary>
    /// Builds in-memory item definitions and containers for tests and destroys the definitions on dispose.
    /// </summary>
    public sealed class ItemTestContext : IDisposable
    {
        private readonly List<ItemDefinition> _createdDefinitions = new();

        public TestItemDefinitionCatalog Catalog { get; }
        public ItemInstanceDataFactory InstanceDataFactory { get; }
        public ItemStackFactory ItemStackFactory { get; }

        public ItemTestContext()
        {
            Catalog = new TestItemDefinitionCatalog();
            InstanceDataFactory = new ItemInstanceDataFactory(Catalog, new CodecRegistry(new IDataCodec[] { new EnchantDataCodec(), new CooldownDataCodec() }));
            ItemStackFactory = new ItemStackFactory(Catalog, InstanceDataFactory);
        }

        public ItemDefinition CreateItem(string name, int maxAmount, params ItemTraitBase[] traits)
        {
            var definition = ScriptableObject.CreateInstance<ItemDefinition>();
            definition.name = name;
            TestReflection.SetAutoProperty(definition, nameof(ItemDefinition.Name), name);
            TestReflection.SetAutoProperty(definition, nameof(ItemDefinition.MaxAmount), maxAmount);
            TestReflection.SetAutoProperty(definition, nameof(ItemDefinition.Traits), traits ?? Array.Empty<ItemTraitBase>());

            Catalog.Register(definition);
            _createdDefinitions.Add(definition);
            return definition;
        }

        public ItemDefinition CreateEquipment(string name, EquipmentSlotType slot, params EquipmentSlotType[] secondarySlots)
        {
            return CreateItem(name, 1, CreateEquippableTrait(slot, secondarySlots));
        }

        public InventoryModel CreateInventory(int capacity)
        {
            return new InventoryModel(capacity, ItemStackFactory);
        }

        public EquipmentModel CreateEquipmentModel(params EquipmentSlotType[] slots)
        {
            return new EquipmentModel(slots, new DefaultEquipmentRules(), ItemStackFactory);
        }

        public ShopModel CreateShop(params ItemDefinition[] infiniteItems)
        {
            return new ShopModel(ItemStackFactory, infiniteItems);
        }

        public void Dispose()
        {
            foreach (var definition in _createdDefinitions)
            {
                if (definition != null)
                {
                    UnityEngine.Object.DestroyImmediate(definition);
                }
            }

            _createdDefinitions.Clear();
        }

        public static ItemStackSnapshot CreateSnapshot(ItemDefinition definition, int amount, IItemInstanceData instanceData = null)
        {
            return new ItemStackSnapshot(definition, instanceData, amount);
        }

        public static EquippableTrait CreateEquippableTrait(EquipmentSlotType slot, params EquipmentSlotType[] secondarySlots)
        {
            var trait = new EquippableTrait();
            TestReflection.SetAutoProperty(trait, nameof(EquippableTrait.Slot), slot);
            TestReflection.SetAutoProperty(trait, nameof(EquippableTrait.SecondarySlots), secondarySlots ?? Array.Empty<EquipmentSlotType>());
            return trait;
        }

        public static UsableTrait CreateUsableTrait(bool consumable, float cooldown)
        {
            var trait = new UsableTrait();
            TestReflection.SetAutoProperty(trait, nameof(UsableTrait.Consumable), consumable);
            TestReflection.SetAutoProperty(trait, nameof(UsableTrait.Cooldown), cooldown);
            return trait;
        }

        public static RestrictionTrait CreateRestrictionTrait(ItemRestrictions restrictions)
        {
            var trait = new RestrictionTrait();
            TestReflection.SetAutoProperty(trait, nameof(RestrictionTrait.Restrictions), restrictions);
            return trait;
        }
    }

    /// <summary>
    /// Catalog that resolves only the definitions registered by a test, ignoring the project assets.
    /// </summary>
    public sealed class TestItemDefinitionCatalog : ItemDefinitionCatalog
    {
        private readonly Dictionary<string, ItemDefinition> _testDefinitions = new();

        public void Register(ItemDefinition definition)
        {
            _testDefinitions[definition.Id] = definition;
        }

        protected override IEnumerable<ItemDefinition> LoadDefinitions()
        {
            return Array.Empty<ItemDefinition>();
        }

        public override ItemDefinition Get(string id)
        {
            if (id != null && _testDefinitions.TryGetValue(id, out var definition))
            {
                return definition;
            }

            return null;
        }

        public override bool TryGet(string id, out ItemDefinition definition)
        {
            if (id == null)
            {
                definition = null;
                return false;
            }

            return _testDefinitions.TryGetValue(id, out definition);
        }
    }
}
