using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Locations;

namespace Assets._Game.Scripts.Entities.Modules
{
    public sealed class LocationModule : EntityModuleBase
    {
        public string CurrentLocationId { get; private set; }
        public string CurrentLocationEntranceId { get; private set; }

        public string ReviveLocationId { get; private set; }
        public string ReviveLocationEntranceId { get; private set; }

        public void SetCurrentLocation(string locationId, string entranceId)
        {
            CurrentLocationId = locationId;
            CurrentLocationEntranceId = entranceId;
        }

        public void SetReviveLocation(string locationId, string entranceId)
        {
            ReviveLocationId = locationId;
            ReviveLocationEntranceId = entranceId;
        }
    }

    public class LocationModuleFactory : IEntityModuleFactory, IEntityModulePersistence
    {
        private readonly NewGameConfig _newGameConfig;
        private readonly LocationCatalog _locationDefinitionCatalog;

        public LocationModuleFactory(
            NewGameConfig newGameConfig,
            LocationCatalog locationDefinitionCatalog)
        {
            _newGameConfig = newGameConfig;
            _locationDefinitionCatalog = locationDefinitionCatalog;
        }

        public EntityModuleBase Create(EntityDefinition entityDefinition)
        {
            return new LocationModule();
        }

        public void Apply(Entity entity, EntitySave entitySave)
        {
            if (!entity.TryGetModule<LocationModule>(out var locationModule)) return;

            if (entitySave.LocationSave == null ||
                string.IsNullOrWhiteSpace(entitySave.LocationSave.LocationId) ||
                !_locationDefinitionCatalog.TryGet(entitySave.LocationSave.LocationId, out _))
            {
                var transitionData = _newGameConfig.LocationTransitionDefinition.TransitionData;
                locationModule.SetCurrentLocation(transitionData.LocationDefinition.Id, transitionData.EntranceDefinition.Id);
                locationModule.SetReviveLocation(string.Empty, string.Empty);
                return;
            }
            else
            {
                locationModule.SetCurrentLocation(entitySave.LocationSave.LocationId, entitySave.LocationSave.EntranceId);
                locationModule.SetReviveLocation(entitySave.LocationSave.ReviveLocationId, entitySave.LocationSave.ReviveEntranceId);
            }
        }

        public void Save(Entity entity, EntitySave entitySave)
        {
            if (!entity.TryGetModule<LocationModule>(out var locationModule)) return;

            entitySave.LocationSave ??= new LocationSave();

            entitySave.LocationSave.LocationId = locationModule.CurrentLocationId;
            entitySave.LocationSave.EntranceId = locationModule.CurrentLocationEntranceId;
            entitySave.LocationSave.ReviveLocationId = locationModule.ReviveLocationId;
            entitySave.LocationSave.ReviveEntranceId = locationModule.ReviveLocationEntranceId;
        }
    }
}
