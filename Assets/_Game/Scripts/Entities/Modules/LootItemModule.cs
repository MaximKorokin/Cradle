using Assets._Game.Scripts.Items;

namespace Assets._Game.Scripts.Entities.Modules
{
    public sealed class LootItemModule : EntityModuleBase
    {
        public ItemDefinition ItemDefinition { get; }
        public int Amount { get; set; }
        public IItemInstanceData InstanceData { get; }
        public ItemStackSnapshot Item => new(ItemDefinition, InstanceData, Amount);

        public LootItemModule(ItemDefinition itemDefinition, int amount, IItemInstanceData instanceData = null)
        {
            ItemDefinition = itemDefinition;
            Amount = amount;
            InstanceData = instanceData;
        }
    }
}
