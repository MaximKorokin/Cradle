using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Quests;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Game.Scripts.UI.DataAggregators
{
    public sealed class QuestsViewData : EntityBoundDataAggregatorBase
    {
        private QuestModule _questModule;

        public IEnumerable<QuestStateSnapshot> AllQuests { get; private set; }

        public QuestsViewData(EntityRepository entityRepository) : base(entityRepository) { }

        protected override void OnBoundEntityChanged()
        {
            if (_questModule != null)
            {
                _questModule.Updated -= OnQuestModuleUpdated;
                _questModule = null;
            }

            if (Entity != null && Entity.TryGetModule<QuestModule>(out var questsModule))
            {
                _questModule = questsModule;
                _questModule.Updated += OnQuestModuleUpdated;
            }

            OnQuestModuleUpdated();
        }

        private void OnQuestModuleUpdated()
        {
            if (_questModule == null)
            {
                AllQuests = new QuestStateSnapshot[0];
                return;
            }

            AllQuests = _questModule.AllQuestSnapshots.ToArray();

            NotifyChanged();
        }

        public override void Dispose()
        {
            base.Dispose();

            if (_questModule != null)
            {
                _questModule.Updated -= OnQuestModuleUpdated;
            }
        }
    }
}
