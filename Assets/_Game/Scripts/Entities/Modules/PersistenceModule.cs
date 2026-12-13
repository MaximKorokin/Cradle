namespace Assets._Game.Scripts.Entities.Modules
{
    public sealed class PersistenceModule : EntityModuleBase
    {
        public string PersistenceKey { get; private set; }
        public bool HasKey => !string.IsNullOrEmpty(PersistenceKey);

        public PersistenceModule(string persistenceKey)
        {
            PersistenceKey = persistenceKey;
        }

        public void SetKeyIfMissing(string persistenceKey)
        {
            if (!HasKey)
            {
                PersistenceKey = persistenceKey;
            }
        }
    }

    public sealed class PersistenceModuleFactory : IEntityModuleFactory
    {
        public EntityModuleBase Create(EntityDefinition entityDefinition)
        {
            if (entityDefinition.TryGetModuleDefinition<PersistenceModuleDefinition>(out var definition))
            {
                return new PersistenceModule(definition.PersistenceKey);
            }
            return null;
        }
    }
}
