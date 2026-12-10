using Assets._Game.Scripts.Quests;
using System;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Quests
{
    /// <summary>
    /// Catalog that resolves only the quests registered by a test, ignoring the project assets.
    /// </summary>
    public sealed class TestQuestDefinitionCatalog : QuestDefinitionCatalog
    {
        private readonly Dictionary<string, QuestDefinition> _testDefinitions = new();

        public void Register(QuestDefinition definition)
        {
            _testDefinitions[definition.Id] = definition;
        }

        protected override IEnumerable<QuestDefinition> LoadDefinitions()
        {
            return Array.Empty<QuestDefinition>();
        }

        public override QuestDefinition Get(string id)
        {
            if (id != null && _testDefinitions.TryGetValue(id, out var definition))
            {
                return definition;
            }

            return null;
        }

        public override bool TryGet(string id, out QuestDefinition definition)
        {
            if (id == null)
            {
                definition = null;
                return false;
            }

            return _testDefinitions.TryGetValue(id, out definition);
        }
    }
}
