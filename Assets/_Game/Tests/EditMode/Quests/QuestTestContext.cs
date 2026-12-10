using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Infrastructure.Storage;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Quests;
using Assets._Game.Scripts.Quests.Objectives;
using Assets._Game.Tests.EditMode.Items;
using System;
using System.Collections.Generic;
using System.Reflection;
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
            ItemTestContext.SetAutoProperty(quest, nameof(QuestDefinition.Title), title);
            ItemTestContext.SetAutoProperty(quest, nameof(QuestDefinition.IsAutoCompletable), isAutoCompletable);
            ItemTestContext.SetAutoProperty(quest, nameof(QuestDefinition.Reward), reward);
            ItemTestContext.SetAutoProperty(quest, nameof(QuestDefinition.Objectives), objectives);
            _createdObjects.Add(quest);
            return quest;
        }

        public static EntityKillsObjectiveDefinition CreateKillObjective(EntityDefinition entity, int requiredAmount)
        {
            var objective = new EntityKillsObjectiveDefinition();
            ItemTestContext.SetAutoProperty(objective, nameof(EntityKillsObjectiveDefinition.Entity), entity);
            ItemTestContext.SetAutoProperty(objective, nameof(ObjectiveDefinition.RequiredAmount), requiredAmount);
            return objective;
        }

        public static ItemsInInventoryObjectiveDefinition CreateItemsObjective(ItemDefinition item, int requiredAmount)
        {
            var objective = new ItemsInInventoryObjectiveDefinition();
            ItemTestContext.SetAutoProperty(objective, nameof(ItemsInInventoryObjectiveDefinition.Item), item);
            ItemTestContext.SetAutoProperty(objective, nameof(ObjectiveDefinition.RequiredAmount), requiredAmount);
            return objective;
        }

        public static LevelObjectiveDefinition CreateLevelObjective(int requiredLevel)
        {
            var objective = new LevelObjectiveDefinition();
            ItemTestContext.SetAutoProperty(objective, nameof(ObjectiveDefinition.RequiredAmount), requiredLevel);
            return objective;
        }

        /// <summary>
        /// Adds a test quest to a catalog that otherwise holds the project assets.
        /// </summary>
        public static void Register(QuestDefinitionCatalog catalog, QuestDefinition quest)
        {
            var field = typeof(DefinitionCatalogBase<QuestDefinition>).GetField("Definitions", BindingFlags.Instance | BindingFlags.NonPublic);
            var definitions = (Dictionary<string, QuestDefinition>)field.GetValue(catalog);
            definitions[quest.Id] = quest;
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
