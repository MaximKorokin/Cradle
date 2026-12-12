using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Shared.Extensions;
using System;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class InventorySystem : EntitySystemBase
    {
        protected override EntityQuery EntityQuery { get; } = new(RestrictionState.Disabled, new[] { typeof(InventoryModule), typeof(StorageModule) });

        public InventorySystem(IGlobalEventBus globalEventBus, EntityRepository repository) : base(globalEventBus, repository)
        {
            TrackGlobalEvent<InventorySortRequest>(OnInventorySortingRequested);
        }

        private void OnInventorySortingRequested(InventorySortRequest request)
        {
            // Sorting moves each stack as a removal plus an addition; one transaction applies their stat changes together
            using (BeginOwnerStatTransaction(request.InventoryModel))
            {
                switch (request.SortingType)
                {
                    case InventorySortingType.ByName:
                        request.InventoryModel.SortByName();
                        break;
                    case InventorySortingType.ByPurpose:
                        request.InventoryModel.SortByPurpose();
                        break;
                }
            }
        }

        private IDisposable BeginOwnerStatTransaction(InventoryModel inventory)
        {
            Entity owner = null;
            IterateAllEntities(entity =>
            {
                if (owner == null && IsOwner(entity, inventory))
                {
                    owner = entity;
                }
            });

            if (owner == null || !owner.TryGetModule<StatModule>(out var statModule))
            {
                return null;
            }

            return statModule.Stats.BeginTransaction();
        }

        private static bool IsOwner(Entity entity, InventoryModel inventory)
        {
            if (entity.TryGetModule<InventoryModule>(out var inventoryModule) && inventoryModule.Inventory == inventory)
            {
                return true;
            }

            return entity.TryGetModule<StorageModule>(out var storageModule) && storageModule.Storage == inventory;
        }
    }

    public readonly struct InventorySortRequest : IGlobalEvent
    {
        public readonly InventoryModel InventoryModel;
        public readonly InventorySortingType SortingType;

        public InventorySortRequest(InventorySortingType sortingType, InventoryModel inventoryModel)
        {
            SortingType = sortingType;
            InventoryModel = inventoryModel;
        }
    }

    public enum InventorySortingType
    {
        ByName = 10,
        ByPurpose = 20,
    }
}
