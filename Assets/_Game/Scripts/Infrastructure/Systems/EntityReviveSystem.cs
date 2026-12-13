using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Shared;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class EntityReviveSystem : SystemBase
    {
        private readonly EntityRepository _entityRepository;
        private readonly EntityReviveConfig _reviveConfig;
        private readonly LocationCatalog _locationCatalog;

        public EntityReviveSystem(
            IGlobalEventBus globalEventBus,
            EntityRepository entityRepository,
            EntityReviveConfig reviveConfig,
            LocationCatalog locationCatalog) : base(globalEventBus)
        {
            _entityRepository = entityRepository;
            _reviveConfig = reviveConfig;
            _locationCatalog = locationCatalog;

            TrackGlobalEvent<EntityReviveRequest>(OnEntityReviveRequested);
        }

        /// <summary>
        /// A revive away moves the entity to its revive destination and revives it there.
        /// Without a destination, or when the move fails, the entity revives where it died;
        /// an entity that left the entity repository during its move is not revived.
        /// </summary>
        private void OnEntityReviveRequested(EntityReviveRequest reviveRequest)
        {
            var entity = reviveRequest.Entity;
            if (reviveRequest.InPlace)
            {
                Revive(entity);
                return;
            }
            if (!TryGetReviveDestination(entity, out var destination))
            {
                SLog.Error($"Entity '{entity.Id}' has no revive destination; reviving it in place.");
                Revive(entity);
                return;
            }

            GlobalEventBus.Publish(new MoveEntityRequest(entity, destination, null, moved =>
            {
                if (moved)
                {
                    Revive(entity);
                    return;
                }
                if (_entityRepository.Contains(entity.Id))
                {
                    SLog.Warn($"Entity '{entity.Id}' could not move to revive location '{destination.Location.name}'; reviving it in place.");
                    Revive(entity);
                }
            }));
        }

        /// <summary>
        /// Picks the first destination that is set: the entity's own revive location,
        /// then the revive transition of its current location, then the configured default.
        /// </summary>
        private bool TryGetReviveDestination(Entity entity, out LocationPlacement destination)
        {
            var locationModule = entity.GetModule<LocationModule>();

            if (!string.IsNullOrEmpty(locationModule.ReviveLocationId))
            {
                if (_locationCatalog.TryGet(locationModule.ReviveLocationId, out var reviveLocation))
                {
                    destination = new LocationPlacement(reviveLocation, locationModule.ReviveLocationEntranceId);
                    return true;
                }
                SLog.Warn($"Entity '{entity.Id}' has unknown revive location '{locationModule.ReviveLocationId}'; using the next revive destination.");
            }

            if (_locationCatalog.TryGet(locationModule.CurrentLocationId, out var currentLocation)
                && currentLocation.ReviveLocationTransitionDefinition != null)
            {
                destination = LocationPlacement.FromTransition(currentLocation.ReviveLocationTransitionDefinition.TransitionData);
                return true;
            }

            if (_reviveConfig.DefaultReviveLocationTransitionDefinition != null)
            {
                destination = LocationPlacement.FromTransition(_reviveConfig.DefaultReviveLocationTransitionDefinition.TransitionData);
                return true;
            }

            destination = default;
            return false;
        }

        private void Revive(Entity entity)
        {
            var healthModule = entity.GetModule<HealthModule>();
            healthModule.Heal(_reviveConfig.HealthRestorePercentage * healthModule.MaxHealth);

            entity.GetModule<AppearanceModule>().RequestSetAnimatorValue(Entities.Units.EntityAnimatorParameterName.ToRevive, true);

            entity.GetModule<RestrictionStateModule>().Remove(RestrictionState.Dead);

            GlobalEventBus.Publish(new EntityRevivedEvent(entity, entity));
        }
    }

    public readonly struct EntityReviveRequest : IGlobalEvent
    {
        public readonly Entity Entity;
        public readonly bool InPlace;

        public EntityReviveRequest(Entity entity, bool inPlace)
        {
            Entity = entity;
            InPlace = inPlace;
        }
    }

    public readonly struct EntityRevivedEvent : IGlobalEvent
    {
        public readonly Entity Entity;
        public readonly Entity Source;

        public EntityRevivedEvent(Entity entity, Entity source)
        {
            Entity = entity;
            Source = source;
        }
    }
}
