using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.Shop;
using System;
using System.Reflection;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Items.Commands
{
    /// <summary>
    /// Builds a player with inventory, equipment and storage, a merchant with a shop and a command handler over them.
    /// </summary>
    public sealed class ItemCommandTestContext : IDisposable
    {
        public static readonly EquipmentSlotKey WeaponSlot = new(EquipmentSlotType.Weapon, 0);
        public static readonly EquipmentSlotKey HelmetSlot = new(EquipmentSlotType.Helmet, 0);
        public static readonly EquipmentSlotKey UtilitySlot = new(EquipmentSlotType.Utility, 0);

        private readonly ItemsConfig _itemsConfig;

        public ItemTestContext Items { get; } = new();
        public GlobalEventBus Bus { get; } = new();
        public EntityRepository Entities { get; } = new();
        public ItemCommandHandler Handler { get; }
        public ItemDefinition Gold { get; }

        public Entity Player { get; private set; }
        public InventoryModel Inventory { get; private set; }
        public EquipmentModel Equipment { get; private set; }
        public InventoryModel Storage { get; private set; }
        public Entity Merchant { get; private set; }
        public ShopModel Shop { get; private set; }

        public ItemContainerPath InventoryPath => ItemContainerPath.Inventory(Player.Id);
        public ItemContainerPath EquipmentPath => ItemContainerPath.Equipment(Player.Id);
        public ItemContainerPath StoragePath => ItemContainerPath.Storage(Player.Id);
        public ItemContainerPath ShopPath => ItemContainerPath.Shop(Merchant.Id);

        public ItemCommandTestContext(int inventoryCapacity = 4)
        {
            Gold = Items.CreateItem("Gold", 1000);
            _itemsConfig = ScriptableObject.CreateInstance<ItemsConfig>();
            var specialItems = new[] { new SpecialItemDefinition { SpecialItemId = SpecialItemId.Gold, ItemDefinition = Gold } };
            typeof(ItemsConfig).GetField("_specialItems", BindingFlags.Instance | BindingFlags.NonPublic).SetValue(_itemsConfig, specialItems);

            Handler = new ItemCommandHandler(Bus, Entities, Items.Catalog, new ItemContainerResolver(Entities), _itemsConfig);
            CreatePlayer(inventoryCapacity);
            CreateMerchant();
        }

        public ItemStackSnapshot CreateStack(ItemDefinition definition, int amount)
        {
            return Items.ItemStackFactory.Create(definition.Id, amount).Snapshot;
        }

        public Entity AddMerchant(ShopModel shop)
        {
            var merchant = new Entity(null);
            merchant.AddModule(new ShopModule(shop, null));
            merchant.MarkCreated();
            Entities.Add(merchant);
            return merchant;
        }

        public void Dispose()
        {
            Items.Dispose();
            UnityEngine.Object.DestroyImmediate(_itemsConfig);
        }

        private void CreatePlayer(int inventoryCapacity)
        {
            Inventory = Items.CreateInventory(inventoryCapacity);
            Equipment = Items.CreateEquipmentModel(EquipmentSlotType.Weapon, EquipmentSlotType.Helmet, EquipmentSlotType.Utility);
            Storage = Items.CreateInventory(inventoryCapacity);

            Player = new Entity(null);
            Player.AddModule(new InventoryModule(Inventory));
            Player.AddModule(new EquipmentModule(Equipment, default));
            Player.AddModule(new StorageModule(Storage));
            Player.AddModule(new SpatialModule());
            Player.AddModule(new RestrictionStateModule());
            Player.MarkCreated();
            Entities.Add(Player);
        }

        private void CreateMerchant()
        {
            Shop = Items.CreateShop();
            Merchant = AddMerchant(Shop);
        }
    }
}
