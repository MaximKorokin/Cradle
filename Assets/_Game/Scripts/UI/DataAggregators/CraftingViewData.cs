using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Services;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Crafting;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Shared;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Game.Scripts.UI.DataAggregators
{
    public sealed class CraftingViewData : EntityBoundDataAggregatorBase
    {
        private readonly ICraftingCalculator _craftingCalculator;
        private readonly InventoryViewData _inventoryViewData;
        private readonly ItemStackFactory _itemStackFactory;

        private CraftingModule _crafterCraftingModule;

        public ItemContainerPath InventoryPath => _inventoryViewData.ContainerPath;
        public InventoryModel InventoryModel => _inventoryViewData.InventoryModel;

        public IEnumerable<CraftingRecipeDefinition> AvailableRecipes => GetRecipes(true);
        public IEnumerable<CraftingRecipeDefinition> UnavailableRecipes => GetRecipes(false);

        public CraftingViewData(
            EntityRepository entityRepository,
            ICraftingCalculator craftingCalculator,
            ItemStackFactory itemStackFactory,
            InventoryViewData inventoryViewData) : base(entityRepository)
        {
            _craftingCalculator = craftingCalculator;
            _inventoryViewData = inventoryViewData;
            _itemStackFactory = itemStackFactory;

            _inventoryViewData.Changed += OnInventoryChanged;
            _inventoryViewData.Invalidated += OnInventoryInvalidated;
        }

        public void SetConsumerEntity(IReadOnlyObservableData<EntryRef> consumerEntityId)
        {
            _inventoryViewData.SetEntityId(consumerEntityId);
        }

        public ItemStackSnapshot GetItemForRecipe(CraftingRecipeDefinition recipe)
        {
            return _itemStackFactory.Create(recipe.Result.ItemDefinition.Id, recipe.Result.Amount).Snapshot;
        }

        public override void Dispose()
        {
            _inventoryViewData.Changed -= OnInventoryChanged;
            _inventoryViewData.Invalidated -= OnInventoryInvalidated;
            _inventoryViewData.Dispose();
            base.Dispose();
        }

        protected override void OnBoundEntityChanged()
        {
            _crafterCraftingModule = Entity?.GetModule<CraftingModule>();
            NotifyChanged();
        }

        private void OnInventoryChanged()
        {
            NotifyChanged();
        }

        private void OnInventoryInvalidated()
        {
            NotifyInvalidated();
        }

        private IEnumerable<CraftingRecipeDefinition> GetRecipes(bool craftable)
        {
            var inventoryModel = _inventoryViewData.InventoryModel;
            if (inventoryModel == null || _crafterCraftingModule == null)
            {
                return Enumerable.Empty<CraftingRecipeDefinition>();
            }

            return _crafterCraftingModule.Recipes.Where(recipe => _craftingCalculator.CanCraftAny(recipe, inventoryModel) == craftable);
        }
    }
}
