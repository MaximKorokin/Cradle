using Assets._Game.Scripts.Shared;
using System.Collections.Generic;

namespace Assets._Game.Scripts.Entities
{
    public interface IEntityViewSpawner
    {
        void SpawnEntityView(Entity entity);
        void DespawnEntityView(Entity entity);
    }

    public sealed class EntityViewService : IEntityViewSpawner
    {
        private readonly Dictionary<Entity, EntityView> _entitiesMapping = new();

        private readonly EntityViewProvider _entityViewProvider;

        public EntityViewService(EntityViewProvider entityViewProvider)
        {
            _entityViewProvider = entityViewProvider;
        }

        public void SpawnEntityView(Entity entity)
        {
            var view = _entityViewProvider.Create(entity.Definition);

            _entitiesMapping[entity] = view;
            view.Bind(entity);
        }

        public void DespawnEntityView(Entity entity)
        {
            if (!_entitiesMapping.TryGetValue(entity, out var view))
            {
                SLog.Error($"No View found for Entity {entity.Definition}");
                return;
            }
            _entityViewProvider.Destroy(view);
            _entitiesMapping.Remove(entity);
        }

        public EntityView GetEntityView(Entity entity)
        {
            if (!_entitiesMapping.TryGetValue(entity, out var view))
            {
                SLog.Error($"No View found for Entity {entity.Definition}");
                return null;
            }
            return view;
        }
    }
}
