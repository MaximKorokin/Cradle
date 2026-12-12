using Assets._Game.Scripts.Entities;
using System;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Entities
{
    /// <summary>
    /// Catalog that resolves only the entity definitions registered by a test, ignoring the project assets.
    /// </summary>
    public sealed class TestEntityDefinitionCatalog : EntityDefinitionCatalog
    {
        private readonly Dictionary<string, EntityDefinition> _testDefinitions = new();

        public void Register(EntityDefinition definition)
        {
            _testDefinitions[definition.Id] = definition;
        }

        protected override IEnumerable<EntityDefinition> LoadDefinitions()
        {
            return Array.Empty<EntityDefinition>();
        }

        public override EntityDefinition Get(string id)
        {
            if (id != null && _testDefinitions.TryGetValue(id, out var definition))
            {
                return definition;
            }

            return null;
        }

        public override bool TryGet(string id, out EntityDefinition definition)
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
