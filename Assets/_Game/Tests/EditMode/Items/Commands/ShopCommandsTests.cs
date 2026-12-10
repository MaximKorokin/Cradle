using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.Shop;
using Assets._Game.Scripts.Items.Traits;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Items.Commands
{
    public sealed class ShopCommandsTests
    {
        private ItemCommandTestContext _context;
        private ItemDefinition _potion;
        private ItemDefinition _sword;
        private ItemDefinition _relic;

        [SetUp]
        public void SetUp()
        {
            _context = new ItemCommandTestContext(inventoryCapacity: 3);
            _potion = _context.Items.CreateItem("Potion", 10);
            _sword = _context.Items.CreateItem("Sword", 1);
            _relic = _context.Items.CreateItem("Relic", 1, ItemTestContext.CreateRestrictionTrait(ItemRestrictions.Unsellable));
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void Buy_EnoughGoldAndSpace_TakesGoldAndGivesItem()
        {
            GiveGold(100);
            _context.Shop.Add(_context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(Buy(shopSlot: 0, inventorySlot: 1, amount: 3, price: 30));

            Assert.IsTrue(result);
            Assert.AreEqual(70, GoldAmount());
            Assert.AreEqual(3, _context.Inventory.Get(new InventorySlot(1)).Value.Amount);
            Assert.AreEqual(2, _context.Shop.Get(new ShopSlot(0)).Value.Amount);
        }

        [Test]
        public void Buy_IntoSlotWithSameItem_StacksItems()
        {
            GiveGold(100);
            _context.Inventory.AddToSlot(new InventorySlot(1), _context.CreateStack(_potion, 4));
            _context.Shop.Add(_context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(Buy(shopSlot: 0, inventorySlot: 1, amount: 3, price: 30));

            Assert.IsTrue(result);
            Assert.AreEqual(7, _context.Inventory.Get(new InventorySlot(1)).Value.Amount);
        }

        [Test]
        [Ignore("Known bug: buying zero items passes the space check, so the price is charged and nothing is delivered")]
        public void Buy_ZeroAmount_ChangesNothing()
        {
            GiveGold(100);
            _context.Shop.Add(_context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(Buy(shopSlot: 0, inventorySlot: 1, amount: 0, price: 10));

            Assert.IsFalse(result);
            Assert.AreEqual(100, GoldAmount());
            Assert.AreEqual(5, _context.Shop.Get(new ShopSlot(0)).Value.Amount);
        }

        [Test]
        public void Buy_NotEnoughGold_ChangesNothing()
        {
            GiveGold(20);
            _context.Shop.Add(_context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(Buy(shopSlot: 0, inventorySlot: 1, amount: 3, price: 30));

            Assert.IsFalse(result);
            Assert.AreEqual(20, GoldAmount());
            Assert.IsNull(_context.Inventory.Get(new InventorySlot(1)));
            Assert.AreEqual(5, _context.Shop.Get(new ShopSlot(0)).Value.Amount);
        }

        [Test]
        public void Buy_TargetSlotHoldsOtherItem_ChangesNothing()
        {
            GiveGold(100);
            _context.Inventory.AddToSlot(new InventorySlot(1), _context.CreateStack(_sword, 1));
            _context.Shop.Add(_context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(Buy(shopSlot: 0, inventorySlot: 1, amount: 3, price: 30));

            Assert.IsFalse(result);
            Assert.AreEqual(100, GoldAmount());
            Assert.AreEqual(_sword, _context.Inventory.Get(new InventorySlot(1)).Value.Definition);
        }

        [Test]
        public void Buy_MissingShopSlot_ReturnsFalse()
        {
            GiveGold(100);

            var result = _context.Handler.Handle(Buy(shopSlot: 5, inventorySlot: 1, amount: 1, price: 10));

            Assert.IsFalse(result);
            Assert.AreEqual(100, GoldAmount());
        }

        [Test]
        public void Buy_InfiniteStock_KeepsShopItem()
        {
            GiveGold(100);
            var shop = _context.Items.CreateShop(_potion);
            var merchant = _context.AddMerchant(shop);
            var command = new BuyFromShopCommand(ItemContainerPath.Shop(merchant.Id), _context.InventoryPath, _context.InventoryPath, 0, 1, 4, 40);

            _context.Handler.Handle(command);

            Assert.AreEqual(4, _context.Inventory.Get(new InventorySlot(1)).Value.Amount);
            Assert.AreEqual(_potion.MaxAmount, shop.Get(new ShopSlot(0)).Value.Amount);
        }

        [Test]
        [Ignore("Known bug: buying more than the shop has delivers only the stock but charges the full price")]
        public void Buy_MoreThanInStock_ChargesOnlyForDeliveredItems()
        {
            GiveGold(100);
            _context.Shop.Add(_context.CreateStack(_potion, 2));

            _context.Handler.Handle(Buy(shopSlot: 0, inventorySlot: 1, amount: 5, price: 50));

            var delivered = _context.Inventory.Get(new InventorySlot(1))?.Amount ?? 0;
            var spent = 100 - GoldAmount();
            // Either the purchase is rejected or the price is reduced in proportion to the delivered amount.
            Assert.AreEqual(50 * delivered, spent * 5, $"Delivered {delivered}, spent {spent}");
        }

        [Test]
        public void Sell_PartOfStack_GivesGoldAndAddsBuyback()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(Sell(inventorySlot: 0, amount: 2, price: 20));

            Assert.IsTrue(result);
            Assert.AreEqual(20, GoldAmount());
            Assert.AreEqual(3, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
            Assert.AreEqual(2, _context.Shop.Get(new ShopSlot(0)).Value.Amount);
        }

        [Test]
        public void Sell_UnsellableItem_ChangesNothing()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_relic, 1));

            var result = _context.Handler.Handle(Sell(inventorySlot: 0, amount: 1, price: 100));

            Assert.IsFalse(result);
            Assert.AreEqual(0, GoldAmount());
            Assert.IsNotNull(_context.Inventory.Get(new InventorySlot(0)));
        }

        [TestCase(0)]
        [TestCase(-1)]
        public void Sell_NonPositiveAmount_ChangesNothing(int amount)
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 5));

            var result = _context.Handler.Handle(Sell(inventorySlot: 0, amount: amount, price: 10));

            Assert.IsFalse(result);
            Assert.AreEqual(0, GoldAmount());
            Assert.AreEqual(5, _context.Inventory.Get(new InventorySlot(0)).Value.Amount);
        }

        [Test]
        public void Sell_EmptySlot_ReturnsFalse()
        {
            var result = _context.Handler.Handle(Sell(inventorySlot: 0, amount: 1, price: 10));

            Assert.IsFalse(result);
            Assert.AreEqual(0, GoldAmount());
        }

        [Test]
        [Ignore("Known bug: selling more than the stack has removes only the stack but pays the full price")]
        public void Sell_MoreThanStack_PaysOnlyForSoldItems()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 3));

            _context.Handler.Handle(Sell(inventorySlot: 0, amount: 5, price: 50));

            var sold = 3 - _context.Inventory.Count(ItemKey.From(_potion, null));
            // Either the sale is rejected or the price is reduced in proportion to the sold amount.
            Assert.AreEqual(50 * sold, GoldAmount() * 5, $"Sold {sold}, received {GoldAmount()}");
        }

        [Test]
        [Ignore("Known bug: selling part of a stack from a full inventory without a gold stack removes the items but the gold does not fit and is lost")]
        public void Sell_PartOfStackFromFullInventory_DoesNotLoseGold()
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_potion, 5));
            _context.Inventory.AddToSlot(new InventorySlot(1), _context.CreateStack(_sword, 1));
            _context.Inventory.AddToSlot(new InventorySlot(2), _context.CreateStack(_sword, 1));

            _context.Handler.Handle(Sell(inventorySlot: 0, amount: 2, price: 20));

            var potionsLeft = _context.Inventory.Get(new InventorySlot(0)).Value.Amount;
            // Either the sale is rejected or the player receives the gold.
            Assert.IsTrue(potionsLeft == 5 || GoldAmount() == 20, $"Potions left {potionsLeft}, gold {GoldAmount()}");
        }

        private void GiveGold(int amount)
        {
            _context.Inventory.AddToSlot(new InventorySlot(0), _context.CreateStack(_context.Gold, amount));
        }

        private int GoldAmount()
        {
            return _context.Inventory.Count(ItemKey.From(_context.Gold, null));
        }

        private BuyFromShopCommand Buy(long shopSlot, long inventorySlot, int amount, int price)
        {
            return new BuyFromShopCommand(_context.ShopPath, _context.InventoryPath, _context.InventoryPath, shopSlot, inventorySlot, amount, price);
        }

        private SellToShopCommand Sell(long inventorySlot, int amount, int price)
        {
            return new SellToShopCommand(_context.ShopPath, _context.InventoryPath, _context.InventoryPath, inventorySlot, amount, price);
        }
    }
}
