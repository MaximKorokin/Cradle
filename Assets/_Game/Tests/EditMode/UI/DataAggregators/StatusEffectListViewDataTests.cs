using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.UI.DataAggregators;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.UI.DataAggregators
{
    public sealed class StatusEffectListViewDataTests
    {
        [Test]
        public void Dispose_NoEntity_DoesNotThrow()
        {
            var entities = new EntityRepository();
            var viewData = new StatusEffectListViewData(entities);
            viewData.SetEntityId(entities.Observe(null));

            Assert.DoesNotThrow(viewData.Dispose);
        }
    }
}
