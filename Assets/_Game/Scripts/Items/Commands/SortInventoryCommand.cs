namespace Assets._Game.Scripts.Items.Commands
{
    public readonly struct SortInventoryCommand : IItemCommand
    {
        public readonly ItemContainerPath Container;
        public readonly InventorySortingType SortingType;

        public SortInventoryCommand(ItemContainerPath container, InventorySortingType sortingType)
        {
            Container = container;
            SortingType = sortingType;
        }
    }

    public enum InventorySortingType
    {
        ByName = 10,
        ByPurpose = 20,
    }
}
