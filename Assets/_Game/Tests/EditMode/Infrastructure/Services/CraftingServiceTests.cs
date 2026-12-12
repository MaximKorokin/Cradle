using Assets._Game.Scripts.Infrastructure.Services;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Crafting;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Services
{
    public sealed class CraftingServiceTests
    {
        private readonly List<CraftingRecipeDefinition> _recipes = new();

        private ItemTestContext _context;
        private CraftingService _service;
        private ItemDefinition _wood;
        private ItemDefinition _stone;
        private ItemDefinition _plank;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemTestContext();
            _service = new CraftingService(_context.ItemStackFactory);
            _wood = _context.CreateItem("Wood", 10);
            _stone = _context.CreateItem("Stone", 10);
            _plank = _context.CreateItem("Plank", 5);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var recipe in _recipes)
            {
                Object.DestroyImmediate(recipe);
            }

            _recipes.Clear();
            _context.Dispose();
        }

        [Test]
        public void CanCraft_NullArgumentsOrNonPositiveCount_ReturnsFalse()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 1));
            var inventory = CreateInventory(4, (_wood, 10));

            Assert.IsFalse(_service.CanCraft(null, 1, inventory));
            Assert.IsFalse(_service.CanCraft(recipe, 1, null));
            Assert.IsFalse(_service.CanCraft(recipe, 0, inventory));
            Assert.IsFalse(_service.CanCraft(recipe, -1, inventory));
        }

        [Test]
        public void CanCraft_EnoughIngredientsAndSpace_ReturnsTrue()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 2), (_stone, 1));
            var inventory = CreateInventory(4, (_wood, 4), (_stone, 2));

            Assert.IsTrue(_service.CanCraft(recipe, 2, inventory));
            Assert.IsTrue(_service.CanCraftAny(recipe, inventory));
        }

        [Test]
        public void CanCraft_NotEnoughOfOneIngredient_ReturnsFalse()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 2), (_stone, 1));
            var inventory = CreateInventory(4, (_wood, 4), (_stone, 1));

            Assert.IsFalse(_service.CanCraft(recipe, 2, inventory));
        }

        [Test]
        public void CanCraft_IngredientsSpreadOverSeveralStacks_CountsAll()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 15));
            var inventory = CreateInventory(4, (_wood, 10), (_wood, 5));

            Assert.IsTrue(_service.CanCraft(recipe, 1, inventory));
        }

        [Test]
        public void CanCraft_ResultDoesNotFit_ReturnsFalse()
        {
            var recipe = CreateRecipe(_plank, 3, (_wood, 1));
            var inventory = CreateInventory(2, (_wood, 10), (_stone, 10));

            Assert.IsFalse(_service.CanCraft(recipe, 1, inventory));
        }

        [Test]
        public void CanCraft_FullInventoryWhereIngredientsFreeTheSlot_ReturnsTrue()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 2));
            var inventory = CreateInventory(1, (_wood, 2));

            Assert.IsTrue(_service.CanCraft(recipe, 1, inventory));
        }

        [Test]
        public void Craft_ValidRecipe_ConsumesIngredientsAndAddsResult()
        {
            var recipe = CreateRecipe(_plank, 2, (_wood, 3), (_stone, 1));
            var inventory = CreateInventory(4, (_wood, 10), (_stone, 5));

            _service.Craft(recipe, 2, inventory);

            Assert.AreEqual(4, inventory.Count(Key(_wood)));
            Assert.AreEqual(3, inventory.Count(Key(_stone)));
            Assert.AreEqual(4, inventory.Count(Key(_plank)));
        }

        [Test]
        public void Craft_ResultAboveMaxStack_SplitsIntoSeveralSlots()
        {
            var recipe = CreateRecipe(_plank, 4, (_wood, 1));
            var inventory = CreateInventory(4, (_wood, 2));

            _service.Craft(recipe, 2, inventory);

            Assert.AreEqual(8, inventory.Count(Key(_plank)));
            Assert.AreEqual(0, inventory.Count(Key(_wood)));
        }

        [Test]
        public void Craft_NotEnoughIngredients_ChangesNothing()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 2), (_stone, 1));
            var inventory = CreateInventory(4, (_wood, 10));
            var changes = 0;
            inventory.Changed += () => changes++;

            _service.Craft(recipe, 1, inventory);

            Assert.AreEqual(10, inventory.Count(Key(_wood)));
            Assert.AreEqual(0, inventory.Count(Key(_plank)));
            Assert.AreEqual(0, changes);
        }

        [Test]
        public void Craft_NoSpaceForResult_ChangesNothing()
        {
            var recipe = CreateRecipe(_plank, 3, (_wood, 1));
            var inventory = CreateInventory(2, (_wood, 10), (_stone, 10));

            _service.Craft(recipe, 1, inventory);

            Assert.AreEqual(10, inventory.Count(Key(_wood)));
            Assert.AreEqual(0, inventory.Count(Key(_plank)));
        }

        [Test]
        public void CalculateMaxCraftable_NullArguments_ReturnsZero()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 1));

            Assert.AreEqual(0, _service.CalculateMaxCraftable(null, CreateInventory(1)));
            Assert.AreEqual(0, _service.CalculateMaxCraftable(recipe, null));
        }

        [Test]
        public void CalculateMaxCraftable_LimitedByScarcestIngredient()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 2), (_stone, 3));
            var inventory = CreateInventory(6, (_wood, 10), (_stone, 7));

            Assert.AreEqual(2, _service.CalculateMaxCraftable(recipe, inventory));
            Assert.IsTrue(_service.CanCraftAny(recipe, inventory));
        }

        [Test]
        public void CalculateMaxCraftable_LimitedBySpace_CountsPartialStacksAndEmptySlots()
        {
            var recipe = CreateRecipe(_plank, 2, (_wood, 1));
            var inventory = CreateInventory(3, (_wood, 10), (_plank, 4));

            // One free plank space in the partial stack plus five in the empty slot.
            Assert.AreEqual(3, _service.CalculateMaxCraftable(recipe, inventory));
        }

        [Test]
        public void CalculateMaxCraftable_FullInventoryWhereIngredientsFreeTheSlot_ReturnsOne()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 2));
            var inventory = CreateInventory(1, (_wood, 2));

            Assert.AreEqual(1, _service.CalculateMaxCraftable(recipe, inventory));
        }

        [Test]
        public void CalculateMaxCraftable_OnlyUsingWholeStackFreesSlot_ReturnsThatCount()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 2));
            var inventory = CreateInventory(1, (_wood, 4));

            // One craft leaves 2 wood in the only slot; two crafts empty it
            Assert.IsFalse(_service.CanCraft(recipe, 1, inventory));
            Assert.AreEqual(2, _service.CalculateMaxCraftable(recipe, inventory));
        }

        [Test]
        public void CalculateMaxCraftable_WithCap_ReturnsCraftableCountWithinCap()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 1));
            var inventory = CreateInventory(2, (_wood, 10));

            var max = _service.CalculateMaxCraftable(recipe, inventory, 3);

            Assert.AreEqual(3, max);
            Assert.IsTrue(_service.CanCraft(recipe, max, inventory));
        }

        [Test]
        public void CalculateMaxCraftable_NoIngredientsFullInventory_ReturnsZero()
        {
            var recipe = CreateRecipe(_plank, 1);
            var inventory = CreateInventory(1, (_wood, 1));

            Assert.AreEqual(0, _service.CalculateMaxCraftable(recipe, inventory));
            Assert.IsFalse(_service.CanCraftAny(recipe, inventory));
        }

        [Test]
        public void CalculateMaxCraftable_ResultMatchesCanCraftBoundary()
        {
            var recipe = CreateRecipe(_plank, 2, (_wood, 1));
            var inventory = CreateInventory(3, (_wood, 10), (_plank, 4));

            var max = _service.CalculateMaxCraftable(recipe, inventory);

            Assert.IsTrue(_service.CanCraft(recipe, max, inventory));
            Assert.IsFalse(_service.CanCraft(recipe, max + 1, inventory));
        }

        [Test]
        public void CanCraft_IngredientWithZeroAmount_IgnoresIt()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 1), (_stone, 0));
            var inventory = CreateInventory(4, (_wood, 3));

            Assert.IsTrue(_service.CanCraft(recipe, 1, inventory));
            Assert.AreEqual(3, _service.CalculateMaxCraftable(recipe, inventory));
        }

        [Test]
        public void CanCraftAny_ResultFitsWithoutFreedSpace_ReturnsTrue()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 1));
            var inventory = CreateInventory(2, (_wood, 5));

            Assert.IsTrue(_service.CanCraftAny(recipe, inventory));
        }

        [Test]
        public void CanCraftAny_NotEnoughIngredients_ReturnsFalse()
        {
            var recipe = CreateRecipe(_plank, 1, (_wood, 2));
            var inventory = CreateInventory(2, (_wood, 1));

            Assert.IsFalse(_service.CanCraftAny(recipe, inventory));
        }

        private InventoryModel CreateInventory(int capacity, params (ItemDefinition Item, int Amount)[] stacks)
        {
            var inventory = _context.CreateInventory(capacity);
            for (int i = 0; i < stacks.Length; i++)
            {
                var stack = _context.ItemStackFactory.Create(stacks[i].Item.Id, stacks[i].Amount);
                inventory.AddToSlot(i, stack.Snapshot);
            }

            return inventory;
        }

        private CraftingRecipeDefinition CreateRecipe(ItemDefinition result, int resultAmount, params (ItemDefinition Item, int Amount)[] ingredients)
        {
            var recipe = ScriptableObject.CreateInstance<CraftingRecipeDefinition>();
            var recipeIngredients = new RecipeIngredient[ingredients.Length];
            for (int i = 0; i < ingredients.Length; i++)
            {
                object ingredient = new RecipeIngredient();
                ItemTestContext.SetAutoProperty(ingredient, nameof(RecipeIngredient.Item), ingredients[i].Item);
                ItemTestContext.SetAutoProperty(ingredient, nameof(RecipeIngredient.Amount), ingredients[i].Amount);
                recipeIngredients[i] = (RecipeIngredient)ingredient;
            }

            object recipeResult = new RecipeResult();
            ItemTestContext.SetAutoProperty(recipeResult, nameof(RecipeResult.ItemDefinition), result);
            ItemTestContext.SetAutoProperty(recipeResult, nameof(RecipeResult.Amount), resultAmount);

            ItemTestContext.SetAutoProperty(recipe, nameof(CraftingRecipeDefinition.Ingredients), recipeIngredients);
            ItemTestContext.SetAutoProperty(recipe, nameof(CraftingRecipeDefinition.Result), (RecipeResult)recipeResult);
            _recipes.Add(recipe);
            return recipe;
        }

        private static ItemKey Key(ItemDefinition definition)
        {
            return ItemKey.From(definition, null);
        }
    }
}
