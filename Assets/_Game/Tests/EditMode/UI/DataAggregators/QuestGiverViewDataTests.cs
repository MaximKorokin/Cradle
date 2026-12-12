using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.UI.DataAggregators;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.UI.DataAggregators
{
    public sealed class QuestGiverViewDataTests
    {
        private EntityRepository _entities;
        private QuestGiverViewData _viewData;

        [SetUp]
        public void SetUp()
        {
            _entities = new EntityRepository();
            _viewData = new QuestGiverViewData(_entities);
        }

        [TearDown]
        public void TearDown()
        {
            _viewData.Dispose();
        }

        [Test]
        public void SetEntityId_NoEntity_ShowsNoQuestGiver()
        {
            _viewData.SetEntityId(_entities.Observe(null));

            Assert.IsNull(_viewData.QuestGiverName);
            Assert.AreEqual(0, _viewData.OfferedQuests.Count);
        }
    }
}
