using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.UI.DataAggregators;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.UI.DataAggregators
{
    public sealed class ItemUseSettingsViewDataTests
    {
        [Test]
        public void SetEntityId_NoEntity_ShowsDefaultSettings()
        {
            var entities = new EntityRepository();
            var viewData = new ItemUseSettingsViewData(entities);

            viewData.SetEntityId(entities.Observe(null));

            Assert.AreEqual(default(ItemUseSettings), viewData.ItemUseSettings);
            viewData.Dispose();
        }
    }
}
