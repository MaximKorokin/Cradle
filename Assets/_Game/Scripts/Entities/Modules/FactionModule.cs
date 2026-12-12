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

            var faction = factionModuleDefinition.Faction;
            var factionId = _factionRelations.Factions.IndexOf(faction);
            if (factionId < 0)
            {
                var factionName = faction != null ? faction.name : "<none>";
                SLog.Error($"Faction {factionName} of entity {entityDefinition.name} is missing from the faction relations table");
            }

            return new FactionModule(factionId);
        }
    }
}
