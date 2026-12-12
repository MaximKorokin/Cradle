using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Quests;
using Assets._Game.Scripts.Shared;
using System.Linq;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class QuestSystem : EntitySystemBase
    {
        private readonly ItemStackFactory _itemStackFactory;
        private readonly QuestDefinitionCatalog _questDefinitionCatalog;

        protected override EntityQuery EntityQuery { get; } =
            new EntityQuery(
                RestrictionState.Disabled | RestrictionState.Dead,
                new[] { typeof(QuestModule) }
            );

        public QuestSystem(
            IGlobalEventBus globalEventBus,
            EntityRepository entityRepository,
            ItemStackFactory itemStackFactory,
            QuestDefinitionCatalog questDefinitionCatalog) : base(globalEventBus, entityRepository)
        {
            _itemStackFactory = itemStackFactory;
            _questDefinitionCatalog = questDefinitionCatalog;

            TrackEntityEvent<LevelChangedEvent>(OnLevelChanged);
            TrackEntityEvent<InventoryChangedEvent>(OnInventoryChanged);
            TrackGlobalEvent<EntityDiedEvent>(OnEntityDied);

            TrackEntityEvent<QuestAddRequest>(OnQuestAddRequested);
            TrackEntityEvent<QuestCompleteRequest>(OnQuestCompleteRequested);
            TrackEntityEvent<QuestAddedEvent>(OnQuestAdded);
            TrackEntityEvent<QuestUpdatedEvent>(OnQuestUpdated);
            TrackEntityEvent<QuestObjectivesCompletedEvent>(OnQuestObjectivesCompleted);
            TrackEntityEvent<QuestCompletedEvent>(OnQuestCompleted);
        }

        private void OnLevelChanged(Entity entity, LevelChangedEvent e)
        {
            var questModule = entity.GetModule<QuestModule>();

            HandleEvent(questModule, e);
        }

        private void OnInventoryChanged(Entity entity, InventoryChangedEvent e)
        {
            var questModule = entity.GetModule<QuestModule>();

            HandleEvent(questModule, e);
        }

        private void OnEntityDied(EntityDiedEvent e)
        {
            if (!EntityQuery.Match(e.Killer))
            {
                return;
            }

            if (!e.Killer.TryGetModule<QuestModule>(out var questModule))
            {
                return;
            }

            HandleEvent(questModule, e);
        }

        private void HandleEvent(QuestModule questModule, IEvent e)
        {
            for (int i = 0; i < questModule.AllQuestStates.Count; i++)
            {
                var quest = questModule.AllQuestStates[i];

                if (quest.IsCompleted)
                {
                    continue;
                }

                // Handle the event for each objective in the quest
                for (int j = 0; j < quest.Objectives.Length; j++)
                {
                    var objective = quest.Objectives[j];
                    objective.HandleEvent(e);
                }
            }
        }

        private void OnQuestAddRequested(Entity entity, QuestAddRequest e)
        {
            if (!_questDefinitionCatalog.TryGet(e.QuestDefinitionId, out var questDefinition))
            {
                SLog.Error($"Cannot add quest {e.QuestDefinitionId} to entity {entity} because it is missing from the catalog");
                return;
            }

            entity.GetModule<QuestModule>().AddQuest(questDefinition);
        }

        private void OnQuestCompleteRequested(Entity entity, QuestCompleteRequest e)
        {
            if (!entity.GetModule<QuestModule>().HasQuest(e.QuestDefinitionId))
            {
                SLog.Error($"Cannot complete quest {e.QuestDefinitionId} because entity {entity} does not contain it");
                return;
            }
            var questState = entity.GetModule<QuestModule>().GetQuestState(e.QuestDefinitionId);

            if (!questState.AreObjectivesCompleted)
            {
                SLog.Warn($"Cannot complete quest {e.QuestDefinitionId} because its objectives are not done");
                return;
            }

            questState.SetCompleted(true);
        }

        private void OnQuestAdded(Entity entity, QuestAddedEvent e)
        {
            var questState = entity.GetModule<QuestModule>().GetQuestState(e.QuestState.Definition.Id);
            InitializeQuest(questState, entity);

            // A quest without objectives raises no objectives completion event, so auto-complete it here
            if (questState.Definition.IsAutoCompletable && questState.Objectives.Length == 0 && !questState.IsCompleted)
            {
                entity.Publish(new QuestCompleteRequest(questState.Definition.Id));
            }
        }

        private void OnQuestUpdated(Entity entity, QuestUpdatedEvent e)
        {
        }

        private void OnQuestObjectivesCompleted(Entity entity, QuestObjectivesCompletedEvent e)
        {
            if (e.QuestState.Definition.IsAutoCompletable)
            {
                entity.Publish(new QuestCompleteRequest(e.QuestState.Definition.Id));
            }
        }

        private void OnQuestCompleted(Entity entity, QuestCompletedEvent e)
        {
            var reward = e.QuestState.Definition.Reward;
            if (reward == null)
            {
                return;
            }

            if (reward.Experience > 0 && entity.TryGetModule<LevelingModule>(out var levelingModule))
            {
                levelingModule.AddExperience(reward.Experience);
            }

            if (reward.ItemRewards != null && reward.ItemRewards.Length > 0)
            {
                entity.TryGetModule<InventoryModule>(out var inventoryModule);
                entity.TryGetModule<SpatialModule>(out var spatialModule);

                foreach (var itemDefinition in reward.ItemRewards)
                {
                    var itemStack = _itemStackFactory.Create(itemDefinition.Id, 1);
                    var snapshot = new ItemStackSnapshot(itemStack.Definition, itemStack.InstanceData, itemStack.Amount);

                    var remaining = snapshot.Amount;
                    if (inventoryModule != null)
                    {
                        remaining -= inventoryModule.Inventory.Add(snapshot);
                    }

                    if (remaining > 0 && spatialModule != null)
                    {
                        GlobalEventBus.Publish(new LootItemDropRequest(entity, spatialModule.Position, itemDefinition, remaining));
                    }
                }
            }
        }

        private void InitializeQuest(QuestState questState, Entity entity)
        {
            foreach (var objective in questState.Objectives)
            {
                objective.Initialize(entity);
            }
        }
    }

    public readonly struct QuestAddRequest : IEntityEvent
    {
        public string QuestDefinitionId { get; }

        public QuestAddRequest(string questDefinitionId)
        {
            QuestDefinitionId = questDefinitionId;
        }
    }

    public readonly struct QuestCompleteRequest : IEntityEvent
    {
        public string QuestDefinitionId { get; }

        public QuestCompleteRequest(string questDefinitionId)
        {
            QuestDefinitionId = questDefinitionId;
        }
    }

    public readonly struct QuestAddedEvent : IEntityEvent
    {
        public QuestStateSnapshot QuestState { get; }

        public QuestAddedEvent(QuestStateSnapshot questState)
        {
            QuestState = questState;
        }
    }

    public readonly struct QuestRemovedEvent : IEntityEvent
    {
        public QuestStateSnapshot QuestState { get; }

        public QuestRemovedEvent(QuestStateSnapshot questState)
        {
            QuestState = questState;
        }
    }

    public readonly struct QuestUpdatedEvent : IEntityEvent
    {
        public QuestStateSnapshot QuestState { get; }

        public QuestUpdatedEvent(QuestStateSnapshot questState)
        {
            QuestState = questState;
        }
    }

    public readonly struct QuestObjectivesCompletedEvent : IEntityEvent
    {
        public QuestStateSnapshot QuestState { get; }

        public QuestObjectivesCompletedEvent(QuestStateSnapshot questState)
        {
            QuestState = questState;
        }
    }

    public readonly struct QuestCompletedEvent : IEntityEvent
    {
        public QuestStateSnapshot QuestState { get; }

        public QuestCompletedEvent(QuestStateSnapshot questState)
        {
            QuestState = questState;
        }
    }
}
