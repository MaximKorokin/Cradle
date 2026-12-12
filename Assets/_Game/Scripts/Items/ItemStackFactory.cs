using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Shared;

namespace Assets._Game.Scripts.Items
{
    public class ItemStackFactory
    {
        private readonly ItemDefinitionCatalog _itemCatalog;
        private readonly ItemInstanceDataFactory _instanceDataFactory;

        public ItemStackFactory(ItemDefinitionCatalog itemCatalog, ItemInstanceDataFactory instanceDataFactory)
        {
            _itemCatalog = itemCatalog;
            _instanceDataFactory = instanceDataFactory;
        }

        public ItemStack Create(string definitionId, int amount)
        {
            var definition = _itemCatalog.Get(definitionId);
            return new ItemStack(definition, _instanceDataFactory.Create(definitionId), amount);
        }

        public ItemStack Create(string definitionId, IItemInstanceData itemInstanceData, int amount)
        {
            var definition = _itemCatalog.Get(definitionId);
            return new ItemStack(definition, itemInstanceData?.Clone(), amount);
        }

        public bool TryLoad(ItemStackSave save, out ItemStack itemStack)
        {
            if (!_itemCatalog.TryGet(save.ItemDefinitionId, out var definition))
            {
                SLog.Error($"Skipping saved item {save.ItemDefinitionId}: its definition is missing from the catalog");
                itemStack = null;
                return false;
            }

            if (save.Amount > definition.MaxAmount)
            {
                SLog.Warn($"Saved stack of {definition.name} has amount {save.Amount} above its MaxAmount {definition.MaxAmount}");
            }

            itemStack = new ItemStack(definition, _instanceDataFactory.Apply(save.InstanceData, definition), save.Amount);
            return true;
        }

        public ItemStack Apply(ItemStack itemStack, ItemStackSave save)
        {
            var definition = _itemCatalog.Get(save.ItemDefinitionId);
            itemStack.Definition = definition;
            itemStack.Amount = save.Amount;
            itemStack.InstanceData = _instanceDataFactory.Apply(save.InstanceData, definition);
            return itemStack;
        }

        public ItemStackSave Save(ItemStackSnapshot itemStack)
        {
            return new ItemStackSave
            {
                ItemDefinitionId = itemStack.Definition.Id,
                Amount = itemStack.Amount,
                InstanceData = _instanceDataFactory.Save(itemStack.InstanceData)
            };
        }
    }
}
