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

    public sealed class LocationModuleFactory : IEntityModuleFactory, IEntityModulePersistence
    {
        private readonly ILocationRegistry _locationRegistry;

        public LocationModuleFactory(ILocationRegistry locationRegistry)
        {
            _locationRegistry = locationRegistry;
        }

        public EntityModuleBase Create(EntityDefinition entityDefinition)
        {
            return new LocationModule();
        }

        public void Apply(Entity entity, EntitySave entitySave)
        {
            // The current location comes from the spawn placement, so only the revive location is restored here
            if (!entity.TryGetModule<LocationModule>(out var locationModule) || entitySave.LocationSave == null)
            {
                return;
            }

            locationModule.SetReviveLocation(entitySave.LocationSave.ReviveLocationId, entitySave.LocationSave.ReviveEntranceId);
        }

        public void Save(Entity entity, EntitySave entitySave)
        {
            if (!entity.TryGetModule<LocationModule>(out var locationModule))
            {
                return;
            }

            entitySave.LocationSave ??= new LocationSave();

            entitySave.LocationSave.LocationId = locationModule.CurrentLocationId;
            entitySave.LocationSave.EntranceId = locationModule.CurrentLocationEntranceId;
            entitySave.LocationSave.ReviveLocationId = locationModule.ReviveLocationId;
            entitySave.LocationSave.ReviveEntranceId = locationModule.ReviveLocationEntranceId;

            if (entity.TryGetModule<SpatialModule>(out var spatialModule))
            {
                // Saved positions are relative to the location origin, which depends on the slot the location is loaded into
                var position = spatialModule.Position;
                entitySave.LocationSave.Position = _locationRegistry.TryGetLoaded(locationModule.CurrentLocationId, out var location)
                    ? location.ToLocal(position)
                    : position;
            }
        }
    }
}
