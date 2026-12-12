using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.UI.DataAggregators;
using Assets._Game.Tests.EditMode.Items;
using Assets._Game.Tests.EditMode.Items.Commands;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.UI.DataAggregators
{
    public sealed class ItemStackPreviewViewDataTests
    {
        private ItemCommandTestContext _context;
        private ItemDefinition _sword;
        private ItemStackPreviewViewData _viewData;
        private int _changes;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemCommandTestContext();
            _sword = _context.Items.CreateItem("Sword", 1);
            _context.Inventory.AddToSlot(new InventorySlot(0), CreateEnchantedSword());
            _context.Inventory.AddToSlot(new InventorySlot(1), CreateEnchantedSword());

            _viewData = new ItemStackPreviewViewData(null, new ItemContainerResolver(_context.Entities), _context.Entities);
            _viewData.Changed += () => _changes++;
        }

        [TearDown]
        public void TearDown()
        {
            _viewData.Dispose();
            _context.Dispose();
        }

        [Test]
        public void SetData_SecondSlot_NotifiesOncePerFirstItemEnchant()
        {
            ShowSlot(0);
            ShowSlot(1);
            _changes = 0;

            GetEnchant(new InventorySlot(0)).Level = 2;

            Assert.AreEqual(1, _changes);
        }

        [Test]
        public void Dispose_AfterSwitchingSlots_IgnoresEnchants()
        {
            ShowSlot(0);
            ShowSlot(1);
            _viewData.Dispose();
            _changes = 0;

            GetEnchant(new InventorySlot(0)).Level = 2;
            GetEnchant(new InventorySlot(1)).Level = 2;

            Assert.AreEqual(0, _changes);
        }

        [Test]
        public void SetData_SlotAfterSnapshot_IgnoresSnapshotEnchant()
        {
            var snapshot = CreateEnchantedSword();
            _viewData.SetData(snapshot, true);
            ShowSlot(1);
            _changes = 0;

            snapshot.InstanceData.TryGet<EnchantInstanceData>(out var enchant);
            enchant.Level = 2;

            Assert.AreEqual(0, _changes);
        }

        [Test]
        public void SetData_Snapshot_NotifiesOnSnapshotEnchant()
        {
            var snapshot = CreateEnchantedSword();
            _viewData.SetData(snapshot, true);
            _changes = 0;

            snapshot.InstanceData.TryGet<EnchantInstanceData>(out var enchant);
            enchant.Level = 2;

            Assert.AreEqual(1, _changes);
        }

        private void ShowSlot(long slotIndex)
        {
            _viewData.SetData(_context.InventoryPath, slotIndex, true);
            _viewData.SetEntityId(_context.Entities.Observe(_context.Player.Id));
        }

        private ItemStackSnapshot CreateEnchantedSword()
        {
            return ItemTestContext.CreateSnapshot(_sword, 1, new EnchantInstanceData(1));
        }

        private EnchantInstanceData GetEnchant(InventorySlot slot)
        {
            _context.Inventory.Get(slot).Value.InstanceData.TryGet<EnchantInstanceData>(out var enchant);
            return enchant;
        }
    }
}
