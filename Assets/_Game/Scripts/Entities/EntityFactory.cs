using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Persistence;
using System.Collections.Generic;

namespace Assets._Game.Scripts.Entities
{
    public class EntityFactory
    {
        private readonly IReadOnlyList<IEntityModuleFactory> _moduleFactories;
        private readonly IReadOnlyList<IEntityModulePersistence> _modulePersistences;

        public EntityFactory(
            IReadOnlyList<IEntityModuleFactory> moduleFactories,
            IReadOnlyList<IEntityModulePersistence> modulePersistences)
        {
            _moduleFactories = moduleFactories;
            _modulePersistences = modulePersistences;
        }

        public Entity Create(EntityDefinition entityDefinition)
        {
            var entity = new Entity(entityDefinition);

            var modules = new List<EntityModuleBase>();

            for (int i = 0; i < _moduleFactories.Count; i++)
            {
                var module = _moduleFactories[i].Create(entityDefinition);
                if (module != null)
                {
                    modules.Add(module);
                    entity.AddModule(module);
                }
            }

            return entity;
        }

        public void Apply(Entity entity, EntitySave save)
        {
            for (int i = 0; i < _modulePersistences.Count; i++)
            {
                _modulePersistences[i].Apply(entity, save);
            }
        }

        public EntitySave Save(Entity entity)
        {
            var save = new EntitySave();
            save.DefinitionId = entity.Definition.Id;

            for (int i = 0; i < _modulePersistences.Count; i++)
            {
                _modulePersistences[i].Save(entity, save);
            }
            return save;
        }
    }
}
