using Assets._Game.Scripts.Locations;
using System;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Locations
{
    /// <summary>
    /// Catalog that resolves only the locations registered by a test, ignoring the project assets.
    /// </summary>
    public sealed class TestLocationCatalog : LocationCatalog
    {
        private readonly Dictionary<string, LocationDefinition> _testDefinitions = new();

        public void Register(LocationDefinition definition)
        {
            _testDefinitions[definition.Id] = definition;
        }

        protected override IEnumerable<LocationDefinition> LoadDefinitions()
        {
            return Array.Empty<LocationDefinition>();
        }

        public override LocationDefinition Get(string id)
        {
            if (id != null && _testDefinitions.TryGetValue(id, out var definition))
            {
                return definition;
            }

            return null;
        }

        public override bool TryGet(string id, out LocationDefinition definition)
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
