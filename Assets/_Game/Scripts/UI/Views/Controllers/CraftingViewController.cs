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
        private readonly ICraftingCalculator _craftingCalculator;

        public CraftingViewController(
            IGlobalEventBus globalEventBus,
            ICraftingCalculator craftingCalculator)
        {
            _globalEventBus = globalEventBus;
            _craftingCalculator = craftingCalculator;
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
            var maxAmount = _craftingCalculator.CalculateMaxCraftable(recipe, Data.InventoryModel, recipe.Result.ItemDefinition.MaxAmount);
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
                amount => _craftingCalculator.CanCraft(recipe, amount, Data.InventoryModel)
                    ? $"Craft {amount}x {recipe.Result.ItemDefinition.Name}?"
                    : $"Not enough space to craft {amount}x {recipe.Result.ItemDefinition.Name}",
                selectedAmount => _globalEventBus.Publish(new CraftRequest(Data.InventoryPath, recipe.Id, selectedAmount)),
                amount => _craftingCalculator.CanCraft(recipe, amount, Data.InventoryModel));
        }
    }
}
