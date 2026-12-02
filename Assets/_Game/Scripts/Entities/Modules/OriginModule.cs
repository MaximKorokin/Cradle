using Assets._Game.Scripts.Infrastructure.Persistence;

namespace Assets._Game.Scripts.Entities.Modules
{
    public sealed class OriginModule : EntityModuleBase
    {
        public string OriginId { get; private set; }
        public OriginType OriginType { get; private set; }

        public OriginModule(string originId, OriginType originType)
        {
            OriginId = originId;
            OriginType = originType;
        }

        public void SetOrigin(string originId, OriginType originType)
        {
            OriginId = originId;
            OriginType = originType;
        }
    }

    public enum OriginType
    {
        None = 0,
        Root = 100, // Players
        Entity = 200, // Summons
        SpawnSpot = 300, // Chests, Shops, NPCs
    }

    public class OriginModuleFactory : IEntityModuleFactory, IEntityModulePersistance
    {
        public EntityModuleBase Create(EntityDefinition entityDefinition)
        {
            return new OriginModule(string.Empty, OriginType.None);
        }

        public void Apply(Entity entity, EntitySave entitySave)
        {
            if (!entity.TryGetModule<OriginModule>(out var originModule) || entitySave.OriginSave == null) return;

            originModule.SetOrigin(entitySave.OriginSave.OriginId, entitySave.OriginSave.OriginType);
        }

        public void Save(Entity entity, EntitySave entitySave)
        {
            if (!entity.TryGetModule<OriginModule>(out var originModule)) return;

            entitySave.OriginSave ??= new OriginSave();

            entitySave.OriginSave.OriginId = originModule.OriginId;
            entitySave.OriginSave.OriginType = originModule.OriginType;
        }
    }
}
