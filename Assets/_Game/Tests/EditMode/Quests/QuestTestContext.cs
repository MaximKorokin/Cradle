using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Quests;
using Assets._Game.Scripts.Quests.Objectives;
using Assets._Game.Tests.EditMode.Items;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Quests
{
    /// <summary>
    /// Builds in-memory quest and entity definitions for tests and destroys them on dispose.
    /// </summary>
    public sealed class QuestTestContext : IDisposable
    {
        private readonly List<ScriptableObject> _createdObjects = new();

        public ItemTestContext Items { get; } = new();

        public EntityDefinition CreateEntityDefinition(string name)
        {
            var definition = ScriptableObject.CreateInstance<EntityDefinition>();
            definition.name = name;
            _createdObjects.Add(definition);
            return definition;
        }

        public QuestDefinition CreateQuest(string title, bool isAutoCompletable, QuestReward reward, params ObjectiveDefinition[] objectives)
        {
            var quest = ScriptableObject.CreateInstance<QuestDefinition>();
            quest.name = title;
            TestReflection.SetAutoProperty(quest, nameof(QuestDefinition.Title), title);
            TestReflection.SetAutoProperty(quest, nameof(QuestDefinition.IsAutoCompletable), isAutoCompletable);
            TestReflection.SetAutoProperty(quest, nameof(QuestDefinition.Reward), reward);
            TestReflection.SetAutoProperty(quest, nameof(QuestDefinition.Objectives), objectives);
            _createdObjects.Add(quest);
            return quest;
        }

        public static EntityKillsObjectiveDefinition CreateKillObjective(EntityDefinition entity, int requiredAmount)
        {
            var objective = new EntityKillsObjectiveDefinition();
            TestReflection.SetAutoProperty(objective, nameof(EntityKillsObjectiveDefinition.Entity), entity);
            TestReflection.SetAutoProperty(objective, nameof(ObjectiveDefinition.RequiredAmount), requiredAmount);
            return objective;
        }

        public static ItemsInInventoryObjectiveDefinition CreateItemsObjective(ItemDefinition item, int requiredAmount)
        {
            var objective = new ItemsInInventoryObjectiveDefinition();
            TestReflection.SetAutoProperty(objective, nameof(ItemsInInventoryObjectiveDefinition.Item), item);
            TestReflection.SetAutoProperty(objective, nameof(ObjectiveDefinition.RequiredAmount), requiredAmount);
            return objective;
        }

        public static LevelObjectiveDefinition CreateLevelObjective(int requiredLevel)
        {
            var objective = new LevelObjectiveDefinition();
            TestReflection.SetAutoProperty(objective, nameof(ObjectiveDefinition.RequiredAmount), requiredLevel);
            return objective;
        }

        public void Dispose()
        {
            foreach (var createdObject in _createdObjects)
            {
                if (createdObject != null)
                {
                    UnityEngine.Object.DestroyImmediate(createdObject);
                }
            }

            _createdObjects.Clear();
            Items.Dispose();
        }
    }
}
