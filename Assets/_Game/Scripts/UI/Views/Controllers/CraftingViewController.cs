using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Services;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Items.Crafting;
using Assets._Game.Scripts.Shared.Extensions;
using Assets._Game.Scripts.UI.DataAggregators;

namespace Assets._Game.Scripts.UI.Views.Controllers
{
    public sealed class CraftingViewController : ViewControllerBase<CraftingView, CraftingViewData>
    {
        private readonly IGlobalEventBus _globalEventBus;
        private readonly CraftingService _craftingService;

        public CraftingViewController(
            IGlobalEventBus globalEventBus,
            CraftingService craftingService)
        {
            _globalEventBus = globalEventBus;
            _craftingService = craftingService;
        }

        public override void Initialize(CraftingView view)
        {
            base.Initialize(view);
            View.RecipeActionClicked += OnRecipeActionClicked;
        }

        public override void Dispose()
        {
            View.RecipeActionClicked -= OnRecipeActionClicked;
            base.Dispose();
        }

        private void OnRecipeActionClicked(CraftingRecipeDefinition recipe)
        {
            // The cap goes into the search, so the returned count is always craftable
            var maxAmount = _craftingService.CalculateMaxCraftable(recipe, Data.InventoryModel, recipe.Result.ItemDefinition.MaxAmount);
            if (maxAmount == 0)
            {
                return;
            }

            WindowUtils.ShowAmountPickerThenConfirmation(
                _globalEventBus,
                maxAmount,
                maxAmount,
                "Confirm Crafting",
                // A smaller count may not fit: freed space depends on how many ingredients are used
                amount => _craftingService.CanCraft(recipe, amount, Data.InventoryModel)
                    ? $"Craft {amount}x {recipe.Result.ItemDefinition.Name}?"
                    : $"Not enough space to craft {amount}x {recipe.Result.ItemDefinition.Name}",
                selectedAmount =>
                {
                    if (_craftingService.CanCraft(recipe, selectedAmount, Data.InventoryModel))
                    {
                        _globalEventBus.Publish(new CraftRequest(Data.InventoryPath, recipe.Id, selectedAmount));
                    }
                });
        }
    }
}
