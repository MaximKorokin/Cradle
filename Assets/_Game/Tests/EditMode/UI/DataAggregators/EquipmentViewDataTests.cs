using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.UI.DataAggregators;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.UI.DataAggregators
{
    public sealed class EquipmentViewDataTests
    {
        private EntityRepository _entities;
        private EquipmentViewData _viewData;

        [SetUp]
        public void SetUp()
        {
            _entities = new EntityRepository();
            _viewData = new EquipmentViewData(new ItemContainerResolver(_entities), _entities);
        }

        [TearDown]
        public void TearDown()
        {
            _viewData.Dispose();
        }

        [Test]
        public void SetEntityId_NoEntity_ShowsNoEquipment()
        {
            _viewData.SetEntityId(_entities.Observe(null));

            Assert.IsNull(_viewData.EquipmentModel);
        }
    }
}
