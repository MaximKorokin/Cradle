using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Traits;
using Assets._Game.Scripts.UI.DataAggregators;
using Assets._Game.Tests.EditMode.Items;
using Assets._Game.Tests.EditMode.Items.Commands;
using NUnit.Framework;
using System.Globalization;
using System.Linq;

namespace Assets._Game.Tests.EditMode.UI.DataAggregators
{
    public sealed class ShopViewDataTests
    {
        private ItemCommandTestContext _context;
        private ShopViewData _viewData;
        private CultureInfo _previousCulture;

        [SetUp]
        public void SetUp()
        {
            _previousCulture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            _context = new ItemCommandTestContext();
            _viewData = new ShopViewData(new ItemContainerResolver(_context.Entities), _context.Entities);
        }

        [TearDown]
        public void TearDown()
        {
            _viewData.Dispose();
            _context.Dispose();
            CultureInfo.CurrentCulture = _previousCulture;
        }

        [TestCase(999, "999")]
        [TestCase(2_500, "2.5k")]
        [TestCase(2_500_000, "2.5M")]
        [TestCase(2_100_000_000, "2.1B")]
        public void Enumerate_ItemPrice_FormatsPriceText(int basePrice, string expectedText)
        {
            var priceTrait = new PriceTrait();
            ItemTestContext.SetAutoProperty(priceTrait, nameof(PriceTrait.BasePrice), basePrice);
            var crown = _context.Items.CreateItem("Crown", 1, priceTrait);
            var merchant = _context.AddMerchant(_context.Items.CreateShop(crown));
            _viewData.SetEntityId(_context.Entities.Observe(merchant.Id));
            _viewData.SetShopData("Jeweller", 1f, 1f, null);

            var slot = _viewData.Enumerate().Single(entry => entry.Item.HasValue);

            Assert.AreEqual(expectedText, slot.PriceText);
        }
    }
}
