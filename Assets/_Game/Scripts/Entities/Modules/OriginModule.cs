using Assets._Game.Scripts.Infrastructure.Persistence;

namespace Assets._Game.Scripts.Entities.Modules
{
    public sealed class OriginModule : EntityModuleBase
    {
        public string OriginId { get; private set; }
        public OriginType OriginType { get; private set; }
        /// <summary>Slot of the spawn spot that spawned the entity, -1 for other origins.</summary>
        public int SpawnSlot { get; private set; }
        /// <summary>A bound entity lives and dies with the location it was spawned in.</summary>
        public bool IsBoundToLocation => OriginType != OriginType.Root;

        public OriginModule(string originId, OriginType originType, int spawnSlot = -1)
        {
            OriginId = originId;
            OriginType = originType;
            SpawnSlot = spawnSlot;
        }
    }

    public enum OriginType
    {
        None = 0,
        Root = 100, // Players
        Entity = 200, // Summons
        SpawnSpot = 300, // Chests, Shops, NPCs
    }

    public sealed class OriginModuleFactory : IEntityModuleFactory, IEntityModulePersistence
    {
        public EntityModuleBase Create(EntityDefinition entityDefinition)
        {
            return new OriginModule(string.Empty, OriginType.None);
        }

        public void Apply(Entity entity, EntitySave entitySave)
        {
            // The spawner sets the origin; the saved origin only marks root records for the game start
        }

        public void Save(Entity entity, EntitySave entitySave)
        {
            if (!entity.TryGetModule<OriginModule>(out var originModule))
            {
                return;
            }

            entitySave.OriginSave ??= new OriginSave();

            entitySave.OriginSave.OriginId = originModule.OriginId;
            entitySave.OriginSave.OriginType = originModule.OriginType;
        }
    }
}
