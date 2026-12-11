using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Items;

namespace Assets._Game.Scripts.Entities.Interactions.Steps
{
    public sealed class LootItemPickupStep : IInteractionStep
    {
        private readonly IGlobalEventBus _globalEventBus;
        private readonly ItemStackFactory _itemInstanceDataFactory;

        private bool _done;

        public LootItemPickupStep(IGlobalEventBus globalEventBus, ItemStackFactory itemInstanceDataFactory)
        {
            _globalEventBus = globalEventBus;
            _itemInstanceDataFactory = itemInstanceDataFactory;
        }

        public void Start(in InteractionContext context) => _done = false;

        public void Cancel(in InteractionContext context) => _done = true;

        public StepStatus Tick(in InteractionContext context, float delta)
        {
            if (_done) return StepStatus.Completed;

            var lootItemModule = context.Target.GetModule<LootItemModule>();
            var inventory = context.Source.GetModule<InventoryModule>().Inventory;
            // Dropped items keep their instance data (e.g. enchant level); loot from tables gets defaults
            var item = lootItemModule.InstanceData != null
                ? _itemInstanceDataFactory.Create(lootItemModule.ItemDefinition.Id, lootItemModule.InstanceData, lootItemModule.Amount)
                : _itemInstanceDataFactory.Create(lootItemModule.ItemDefinition.Id, lootItemModule.Amount);
            var added = inventory.Add(item.Snapshot);

            if (added <= 0)
            {
                return StepStatus.Failed;
            }

            lootItemModule.Amount -= added;

            if (lootItemModule.Amount <= 0)
            {
                _globalEventBus.Publish(new DespawnEntityRequest(context.Target));
            }

            _done = true;
            return StepStatus.Completed;
        }
    }
}
