using Assets._Game.Scripts.Infrastructure.Persistence;
using System.Linq;

namespace Assets._Game.Scripts.Items.Inventory
{
    public class InventoryModelFactory
    {
        private readonly ItemStackFactory _itemStackFactory;

        public InventoryModelFactory(ItemStackFactory itemStackFactory)
        {
            _itemStackFactory = itemStackFactory;
        }

        public InventoryModel Create(int slotsAmount)
        {
            return new InventoryModel(slotsAmount, _itemStackFactory);
        }

        public InventoryModel Apply(InventoryModel model, InventorySave save)
        {
            if (save != null && save.Items != null)
            {
                foreach (var item in save.Items)
                {
                    if (_itemStackFactory.TryCreate(item.Stack, out var itemStack))
                    {
                        model.AddToSlot(item.Slot, itemStack.Snapshot);
                    }
                }
            }

            return model;
        }

        public InventorySave Save(InventoryModel model)
        {
            var save = new InventorySave
            {
                Items = model.Enumerate()
                    .Where(slot => slot.Snapshot != null)
                    .Select(slot => new InventorySlotSave
                    {
                        Slot = slot.Slot.Index,
                        Stack = _itemStackFactory.Save(slot.Snapshot.Value)
                    })
                    .ToArray()
            };
            return save;
        }
    }
}
