using Assets._Game.Scripts.Infrastructure.Storage;
using Assets._Game.Scripts.Locations;
using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.Serialization;

namespace Assets._Game.Tests.EditMode.Locations
{
    /// <summary>
    /// Builds a location catalog that holds only the locations given by a test, ignoring the project assets.
    /// </summary>
    public static class TestLocationCatalog
    {
        public static LocationCatalog Create(params LocationDefinition[] locations)
        {
            // The catalog constructor loads every location asset, so the catalog is created without running it
            var catalog = (LocationCatalog)FormatterServices.GetUninitializedObject(typeof(LocationCatalog));
            var definitionsField = typeof(DefinitionCatalogBase<LocationDefinition>).GetField("Definitions", BindingFlags.Instance | BindingFlags.NonPublic);
            if (definitionsField == null)
            {
                throw new InvalidOperationException("DefinitionCatalogBase has no 'Definitions' field to fill.");
            }

            var definitions = new Dictionary<string, LocationDefinition>();
            foreach (var location in locations)
            {
                definitions[location.Id] = location;
            }
            definitionsField.SetValue(catalog, definitions);
            return catalog;
        }
    }
}
