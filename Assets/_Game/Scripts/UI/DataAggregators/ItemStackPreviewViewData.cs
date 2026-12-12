using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.UI.DataFormatters;

namespace Assets._Game.Scripts.UI.DataAggregators
{
    public sealed class ItemStackPreviewViewData : ItemContainerDataAggregatorBase
    {
        private readonly ItemStackFormatter _itemStackFormatter;

        private ItemContainerPath _itemContainerPath;
        private long _slotIndex;
        private bool _provideFullData;

        private ItemStackSnapshot? _itemStackSnapshot;
        private IItemInstanceData _observedInstanceData;

        public ItemStackPreviewViewData(
            ItemStackFormatter itemStackFormatter,
            ItemContainerResolver itemContainerResolver,
            EntityRepository entityRepository) : base(itemContainerResolver, entityRepository)
        {
            _itemStackFormatter = itemStackFormatter;
        }

        public ItemStackDisplayData GetDisplayData()
        {
            var itemStackSnapshot = GetItemStackSnapshot();

            if (!itemStackSnapshot.HasValue)
            {
                return default;
            }

            var equipmentPath = ItemContainerPath.Equipment(_itemContainerPath.EntityId);
            ItemContainerResolver.TryResolveContainer(equipmentPath, out EquipmentModel equipmentModel);

            return _itemStackFormatter.FormatData((itemStackSnapshot.Value, equipmentModel, _provideFullData));
        }

        public void SetData(ItemContainerPath itemContainerPath, long slotIndex, bool provideFullData)
        {
            _itemContainerPath = itemContainerPath;
            _slotIndex = slotIndex;
            _provideFullData = provideFullData;
            _itemStackSnapshot = null;

            ObserveInstanceData(null);
            NotifyChanged();
        }

        /// <summary> Binds to snapshot directly </summary>
        public void SetData(ItemStackSnapshot? itemStackSnapshot, bool provideFullData)
        {
            _itemContainerPath = default;
            _slotIndex = default;
            _provideFullData = provideFullData;
            _itemStackSnapshot = itemStackSnapshot;

            ObserveInstanceData(itemStackSnapshot?.InstanceData);
            NotifyChanged();
        }

        public override void Dispose()
        {
            base.Dispose();

            ObserveInstanceData(null);
        }

        private void ObserveInstanceData(IItemInstanceData instanceData)
        {
            if (_observedInstanceData != null)
            {
                _observedInstanceData.Changed -= OnItemStackInstanceDataChanged;
            }

            _observedInstanceData = instanceData;

            if (_observedInstanceData != null)
            {
                _observedInstanceData.Changed += OnItemStackInstanceDataChanged;
            }
        }

        private void OnItemStackInstanceDataChanged(IItemInstanceData instanceData)
        {
            NotifyChanged();
        }

        protected override ItemContainerPath GetContainerPath(string entityId)
        {
            return new(entityId, _itemContainerPath.ContainerId);
        }

        private ItemStackSnapshot? GetItemStackSnapshot()
        {
            if (_itemContainerPath == default)
            {
                return _itemStackSnapshot;
            }

            if (!ItemContainerResolver.TryResolveContainer(_itemContainerPath, out var container))
            {
                return null;
            }

            return container.Get(_slotIndex);
        }
    }
}
