using System;

namespace Assets._Game.Scripts.Entities.Modules
{
    public sealed class PersistenceModule : EntityModuleBase
    {
        public string PersistenceKey { get; private set; }
        public bool HasKey => PersistenceKey != null;

        public void SetKey(string persistenceKey)
        {
            if (HasKey)
            {
                throw new InvalidOperationException($"Persistence key '{PersistenceKey}' is already set and cannot change to '{persistenceKey}'.");
            }

            PersistenceKey = persistenceKey;
        }
    }

    public sealed class PersistenceModuleFactory : IEntityModuleFactory
    {
        public EntityModuleBase Create(EntityDefinition entityDefinition)
        {
            if (entityDefinition.TryGetModuleDefinition<PersistenceModuleDefinition>(out _))
            {
                return new PersistenceModule();
            }
            return null;
        }
    }
}
