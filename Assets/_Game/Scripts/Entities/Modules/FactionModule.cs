using Assets._Game.Scripts.Entities.Faction;
using Assets._Game.Scripts.Shared;

namespace Assets._Game.Scripts.Entities.Modules
{
    public class FactionModule : EntityModuleBase
    {
        public int FactionId { get; }

        public FactionModule(int factionId)
        {
            FactionId = factionId;
        }
    }

    public class FactionModuleFactory : IEntityModuleFactory
    {
        private readonly FactionRelations _factionRelations;

        public FactionModuleFactory(FactionRelations factionRelations)
        {
            _factionRelations = factionRelations;
        }

        public EntityModuleBase Create(EntityDefinition entityDefinition)
        {
            if (!entityDefinition.TryGetModuleDefinition<FactionModuleDefinition>(out var factionModuleDefinition))
            {
                return null;
            }

            var factionId = _factionRelations.Factions.IndexOf(factionModuleDefinition.Faction);
            if (factionId < 0)
            {
                SLog.Error($"Entity {entityDefinition.name} has a faction missing from the faction relations table; it is neutral to everyone");
            }

            return new FactionModule(factionId);
        }
    }
}
