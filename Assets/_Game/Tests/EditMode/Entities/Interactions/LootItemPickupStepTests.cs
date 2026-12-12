using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Interactions;
using Assets._Game.Scripts.Entities.Interactions.Steps;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Entities.Interactions
{
    public sealed class LootItemPickupStepTests
    {
        private ItemTestContext _items;
        private InventoryModel _inventory;
        private Entity _picker;
        private LootItemPickupStep _step;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestContext();
            _inventory = _items.CreateInventory(2);
            _picker = new Entity(null);
            _picker.AddModule(new InventoryModule(_inventory));
            _step = new LootItemPickupStep(new GlobalEventBus(), _items.ItemStackFactory);
        }

        [TearDown]
        public void TearDown()
        {
            _items.Dispose();
        }

        [Test]
        public void Tick_LootWithInstanceData_AddsItemWithSameData()
        {
            var sword = _items.CreateItem("Sword", 1);
            var loot = CreateLoot(sword, 1, new EnchantInstanceData(3));
            var context = new InteractionContext(_picker, loot, null);
            _step.Start(context);

            var status = _step.Tick(context, 0f);

            Assert.AreEqual(StepStatus.Completed, status);
            var picked = _inventory.Get(new InventorySlot(0));
            Assert.IsNotNull(picked);
            Assert.IsTrue(picked.Value.InstanceData.TryGet<EnchantInstanceData>(out var enchant));
            Assert.AreEqual(3, enchant.Level);
        }

        [Test]
        public void Tick_LootWithoutInstanceData_AddsPlainItem()
        {
            var scroll = _items.CreateItem("Scroll", 10);
            var loot = CreateLoot(scroll, 4, null);
            var context = new InteractionContext(_picker, loot, null);
            _step.Start(context);

            _step.Tick(context, 0f);

            var picked = _inventory.Get(new InventorySlot(0));
            Assert.IsNotNull(picked);
            Assert.AreEqual(scroll, picked.Value.Definition);
            Assert.AreEqual(4, picked.Value.Amount);
        }

        private static Entity CreateLoot(ItemDefinition definition, int amount, IItemInstanceData instanceData)
        {
            var loot = new Entity(null);
            loot.AddModule(new LootItemModule(definition, amount, instanceData));
            return loot;
        }
    }
}
