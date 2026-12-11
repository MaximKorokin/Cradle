using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Crafting;
using Assets._Game.Scripts.Items.Inventory;

namespace Assets._Game.Scripts.Infrastructure.Services
{
    public sealed class CraftingService
    {
        private readonly ItemStackFactory _itemStackFactory;

        public CraftingService(ItemStackFactory itemStackFactory)
        {
            _itemStackFactory = itemStackFactory;
        }

        public bool CanCraft(CraftingRecipeDefinition recipe, int craftCount, InventoryModel inventoryModel)
        {
            if (recipe == null || inventoryModel == null || craftCount <= 0)
                return false;

            // Check if we have enough ingredients
            foreach (var ingredient in recipe.Ingredients)
            {
                var key = ItemKey.From(ingredient.Item, null);
                var totalRequired = ingredient.Amount * craftCount;
                if (inventoryModel.Count(key) < totalRequired)
                {
                    return false;
                }
            }

            // Check space for the result after the ingredients are gone, as Craft does it in that order
            var simulated = CopyInventory(inventoryModel);
            RemoveIngredients(recipe, craftCount, simulated);
            var totalResultAmount = recipe.Result.Amount * craftCount;
            var resultSnapshot = _itemStackFactory.Create(recipe.Result.ItemDefinition.Id, totalResultAmount).Snapshot;
            var canAddAmount = simulated.PreviewAdd(resultSnapshot);

            if (canAddAmount < totalResultAmount)
            {
                return false;
            }

            return true;
        }

        public bool CanCraftAny(CraftingRecipeDefinition recipe, InventoryModel inventoryModel)
        {
            return CanCraft(recipe, 1, inventoryModel);
        }

        public int CalculateMaxCraftable(CraftingRecipeDefinition recipe, InventoryModel inventoryModel)
        {
            if (recipe == null || inventoryModel == null)
                return 0;

            if (recipe.Ingredients.Length == 0)
                return int.MaxValue;

            int maxCraftable = int.MaxValue;

            // Check ingredient availability
            foreach (var ingredient in recipe.Ingredients)
            {
                var key = ItemKey.From(ingredient.Item, null);
                var available = inventoryModel.Count(key);
                int possibleCrafts = available / ingredient.Amount;
                maxCraftable = System.Math.Min(maxCraftable, possibleCrafts);
            }

            // Consumed ingredients can free space, and more crafts may free more of it,
            // so look for the largest count that fits instead of using a space formula
            for (int count = maxCraftable; count > 0; count--)
            {
                if (CanCraft(recipe, count, inventoryModel))
                {
                    return count;
                }
            }

            return 0;
        }

        private static void RemoveIngredients(CraftingRecipeDefinition recipe, int craftCount, InventoryModel inventoryModel)
        {
            foreach (var ingredient in recipe.Ingredients)
            {
                var key = ItemKey.From(ingredient.Item, null);
                var totalToRemove = ingredient.Amount * craftCount;
                inventoryModel.Remove(key, totalToRemove);
            }
        }

        private InventoryModel CopyInventory(InventoryModel source)
        {
            var copy = new InventoryModel(source.Capacity, _itemStackFactory);
            foreach (var (slot, snapshot) in source.Enumerate())
            {
                if (snapshot != null)
                {
                    copy.AddToSlot(slot, snapshot.Value);
                }
            }

            return copy;
        }

        public void Craft(CraftingRecipeDefinition recipe, int craftCount, InventoryModel inventoryModel)
        {
            if (recipe == null || inventoryModel == null || craftCount <= 0)
                return;

            if (!CanCraft(recipe, craftCount, inventoryModel))
                return;

            RemoveIngredients(recipe, craftCount, inventoryModel);

            // Add result
            var totalResultAmount = recipe.Result.Amount * craftCount;
            var resultSnapshot = _itemStackFactory.Create(recipe.Result.ItemDefinition.Id, totalResultAmount).Snapshot;
            inventoryModel.Add(resultSnapshot);
        }
    }
}
