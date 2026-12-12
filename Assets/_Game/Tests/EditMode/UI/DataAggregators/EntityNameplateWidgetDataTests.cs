using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.UI.DataAggregators;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.UI.DataAggregators
{
    public sealed class EntityNameplateWidgetDataTests
    {
        private EntityRepository _entities;
        private EntityNameplateWidgetData _viewData;
        private EntityDefinition _wolf;
        private EntityDefinition _crate;

        [SetUp]
        public void SetUp()
        {
            _entities = new EntityRepository();
            _viewData = new EntityNameplateWidgetData(_entities);
            _wolf = CreateDefinition("Wolf");
            _crate = CreateDefinition("Crate");
        }

        [TearDown]
        public void TearDown()
        {
            _viewData.Dispose();
            Object.DestroyImmediate(_wolf);
            Object.DestroyImmediate(_crate);
        }

        [Test]
        public void SetEntityId_NoEntity_ShowsNoNameplate()
        {
            _viewData.SetEntityId(_entities.Observe(null));

            Assert.IsNull(_viewData.Name);
            Assert.IsFalse(_viewData.ShouldViewHealthBar);
        }

        [Test]
        public void SetEntityId_EntityWithoutHealth_ShowsItsName()
        {
            _viewData.SetEntityId(_entities.Observe(CreateEntity(_wolf, new HealthModule()).Id));

            _viewData.SetEntityId(_entities.Observe(CreateEntity(_crate).Id));

            Assert.AreEqual("Crate", _viewData.Name);
            Assert.IsFalse(_viewData.ShouldViewHealthBar);
        }

        private Entity CreateEntity(EntityDefinition definition, params IEntityModule[] modules)
        {
            var entity = new Entity(definition);
            foreach (var module in modules)
            {
                entity.AddModule(module);
            }
            entity.MarkCreated();
            _entities.Add(entity);
            return entity;
        }

        private static EntityDefinition CreateDefinition(string displayName)
        {
            var definition = ScriptableObject.CreateInstance<EntityDefinition>();
            ItemTestContext.SetAutoProperty(definition, nameof(EntityDefinition.DisplayName), displayName);
            return definition;
        }
    }
}
