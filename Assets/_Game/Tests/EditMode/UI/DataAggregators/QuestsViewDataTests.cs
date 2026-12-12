using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Quests;
using Assets._Game.Scripts.UI.DataAggregators;
using Assets._Game.Tests.EditMode.Quests;
using NUnit.Framework;
using System.Linq;

namespace Assets._Game.Tests.EditMode.UI.DataAggregators
{
    public sealed class QuestsViewDataTests
    {
        private QuestTestContext _context;
        private EntityRepository _entities;
        private QuestsViewData _viewData;
        private QuestDefinition _hunt;

        [SetUp]
        public void SetUp()
        {
            _context = new QuestTestContext();
            _entities = new EntityRepository();
            _viewData = new QuestsViewData(_entities);
            _hunt = _context.CreateQuest("Hunt", false, null);
        }

        [TearDown]
        public void TearDown()
        {
            _viewData.Dispose();
            _context.Dispose();
        }

        [Test]
        public void SetEntityId_EntityWithoutQuests_ShowsNoQuests()
        {
            var questGiver = CreateEntity(new QuestModule());
            questGiver.GetModule<QuestModule>().AddQuest(_hunt);
            _viewData.SetEntityId(_entities.Observe(questGiver.Id));

            _viewData.SetEntityId(_entities.Observe(CreateEntity().Id));

            Assert.AreEqual(0, _viewData.AllQuests.Count());
        }

        private Entity CreateEntity(params IEntityModule[] modules)
        {
            var entity = new Entity(null);
            foreach (var module in modules)
            {
                entity.AddModule(module);
            }
            entity.MarkCreated();
            _entities.Add(entity);
            return entity;
        }
    }
}
