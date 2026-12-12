using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Shared;

namespace Assets._Game.Scripts.Entities.Modules
{
    public sealed class LocationModule : EntityModuleBase
    {
        public string CurrentLocationId { get; private set; }

        public string ReviveLocationId { get; private set; }
        public string ReviveLocationEntranceId { get; private set; }

        public void SetCurrentLocation(string locationId)
        {
            CurrentLocationId = locationId;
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
            entitySave.LocationSave.ReviveLocationId = locationModule.ReviveLocationId;
            entitySave.LocationSave.ReviveEntranceId = locationModule.ReviveLocationEntranceId;

            if (entity.TryGetModule<SpatialModule>(out var spatialModule))
            {
                // Saved positions are relative to the location origin, which depends on the slot the location is loaded into
                var position = spatialModule.Position;
                if (_locationRegistry.TryGetLoaded(locationModule.CurrentLocationId, out var location))
                {
                    position = location.ToLocal(position);
                }
                else
                {
                    SLog.Warn($"Entity '{entity.Id}' is saved with its world position because its location '{locationModule.CurrentLocationId}' is not loaded.");
                }
                entitySave.LocationSave.Position = position;
            }
        }
    }
}
