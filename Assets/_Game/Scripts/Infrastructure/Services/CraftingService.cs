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
            {
                return false;
            }

            if (GetMaxCraftsByIngredients(recipe, inventoryModel) < craftCount)
            {
                return false;
            }

            return FitsAfterIngredients(recipe, craftCount, inventoryModel, CreateEmptyCopy(inventoryModel));
        }

        public bool CanCraftAny(CraftingRecipeDefinition recipe, InventoryModel inventoryModel)
        {
            // Not CanCraft(1): consuming more ingredients can free a slot that one craft does not
            return CalculateMaxCraftable(recipe, inventoryModel) > 0;
        }

        public int CalculateMaxCraftable(CraftingRecipeDefinition recipe, InventoryModel inventoryModel, int maxCount = int.MaxValue)
        {
            if (recipe == null || inventoryModel == null || maxCount <= 0)
            {
                return 0;
            }

            if (recipe.Ingredients.Length == 0)
            {
                return maxCount;
            }

            var upperBound = System.Math.Min(GetMaxCraftsByIngredients(recipe, inventoryModel), maxCount);
            if (upperBound <= 0)
            {
                return 0;
            }

            // Fewer crafts free no more space than the most crafts do, so the space left after
            // removing the ingredients of upperBound crafts caps the count from above
            var working = CreateEmptyCopy(inventoryModel);
            CopySlots(inventoryModel, working);
            RemoveIngredients(recipe, upperBound, working);
            var resultSpace = working.PreviewAdd(_itemStackFactory.Create(recipe.Result.ItemDefinition.Id, int.MaxValue / 2).Snapshot);
            upperBound = System.Math.Min(upperBound, resultSpace / recipe.Result.Amount);

            // Freed space is not monotonic (one craft may not empty a slot that two crafts do),
            // so look for the largest count that fits
            for (int count = upperBound; count > 0; count--)
            {
                if (FitsAfterIngredients(recipe, count, inventoryModel, working))
                {
                    return count;
                }
            }

            return 0;
        }

        public void Craft(CraftingRecipeDefinition recipe, int craftCount, InventoryModel inventoryModel)
        {
            if (recipe == null || inventoryModel == null || craftCount <= 0)
                return;

            if (!CanCraft(recipe, craftCount, inventoryModel))
                return;

            RemoveIngredients(recipe, craftCount, inventoryModel);

            // Add result
            inventoryModel.Add(CreateResult(recipe, craftCount));
        }

        private static int GetMaxCraftsByIngredients(CraftingRecipeDefinition recipe, InventoryModel inventoryModel)
        {
            int maxCrafts = int.MaxValue;
            foreach (var ingredient in recipe.Ingredients)
            {
                var key = ItemKey.From(ingredient.Item, null);
                maxCrafts = System.Math.Min(maxCrafts, inventoryModel.Count(key) / ingredient.Amount);
            }

            return maxCrafts;
        }

        // Checks space for the result after the ingredients are gone, as Craft does it in that order.
        // The working inventory is overwritten with the source contents first.
        private bool FitsAfterIngredients(CraftingRecipeDefinition recipe, int craftCount, InventoryModel source, InventoryModel working)
        {
            CopySlots(source, working);
            RemoveIngredients(recipe, craftCount, working);
            var totalResultAmount = recipe.Result.Amount * craftCount;
            return working.PreviewAdd(CreateResult(recipe, craftCount)) >= totalResultAmount;
        }

        private ItemStackSnapshot CreateResult(CraftingRecipeDefinition recipe, int craftCount)
        {
            return _itemStackFactory.Create(recipe.Result.ItemDefinition.Id, recipe.Result.Amount * craftCount).Snapshot;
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

        private InventoryModel CreateEmptyCopy(InventoryModel source)
        {
            return new InventoryModel(source.Capacity, _itemStackFactory);
        }

        private static void CopySlots(InventoryModel source, InventoryModel target)
        {
            foreach (var (slot, snapshot) in source.Enumerate())
            {
                var existing = target.Get(slot);
                if (existing != null)
                {
                    target.RemoveFromSlot(slot, existing.Value.Amount);
                }

                if (snapshot != null)
                {
                    target.AddToSlot(slot, snapshot.Value);
                }
            }
        }
    }
}
