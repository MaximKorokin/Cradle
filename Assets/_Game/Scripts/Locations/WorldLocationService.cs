using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets._Game.Scripts.Locations
{
    public interface ILocationRegistry
    {
        bool TryGetLoaded(string locationId, out LoadedLocation location);
    }

    /// <summary>
    /// Keeps several locations loaded at once, each in its own slot along the X axis,
    /// and places and moves entities between them.
    /// </summary>
    public sealed class WorldLocationService : ILocationRegistry
    {
        private readonly IGlobalEventBus _globalEventBus;
        private readonly EntityRepository _entityRepository;
        private readonly ILocationSceneLoader _sceneLoader;
        private readonly LocationConfig _locationConfig;

        private readonly Dictionary<string, LoadedLocation> _loadedLocations = new();
        private readonly Dictionary<string, Task<LoadedLocation>> _loadingLocations = new();
        private readonly Dictionary<string, float> _idleTimes = new();
        private readonly Dictionary<string, int> _pendingArrivals = new();
        private readonly HashSet<int> _usedSlots = new();
        private readonly HashSet<string> _movingEntityIds = new();

        public WorldLocationService(
            IGlobalEventBus globalEventBus,
            EntityRepository entityRepository,
            ILocationSceneLoader sceneLoader,
            LocationConfig locationConfig)
        {
            _globalEventBus = globalEventBus;
            _entityRepository = entityRepository;
            _sceneLoader = sceneLoader;
            _locationConfig = locationConfig;
        }

        public static bool IsBoundToLocation(Entity entity)
        {
            return !entity.TryGetModule<OriginModule>(out var originModule) || originModule.IsBoundToLocation;
        }

        public bool TryGetLoaded(string locationId, out LoadedLocation location)
        {
            if (locationId == null)
            {
                location = null;
                return false;
            }

            return _loadedLocations.TryGetValue(locationId, out location);
        }

        public Task<LoadedLocation> EnsureLoadedAsync(LocationDefinition definition)
        {
            if (_loadedLocations.TryGetValue(definition.Id, out var location))
            {
                return Task.FromResult(location);
            }

            if (_loadingLocations.TryGetValue(definition.Id, out var loading))
            {
                return loading;
            }

            var load = LoadAsync(definition);
            // A load that finished inside the call has already removed its entry
            if (!load.IsCompleted)
            {
                _loadingLocations[definition.Id] = load;
            }
            return load;
        }

        public void Place(Entity entity, LoadedLocation location, LocationPlacement placement)
        {
            var worldPosition = location.GetWorldPosition(placement);
            var locationModule = entity.GetModule<LocationModule>();
            var fromLocationId = locationModule.CurrentLocationId;
            var toLocationId = location.Definition.Id;

            locationModule.SetCurrentLocation(toLocationId, placement.EntranceId);
            if (entity.TryGetModule<SpatialModule>(out var spatialModule))
            {
                spatialModule.SynchronizePosition(worldPosition);
            }
            _idleTimes[toLocationId] = 0f;

            _globalEventBus.Publish(new EntityLocationChangedEvent(entity, fromLocationId, toLocationId));
        }

        /// <summary>
        /// Loads the destination if needed and teleports the entity there. Fails for an entity bound to its location,
        /// for an entity that is already moving and when the destination cannot be loaded; the entity then stays where it was.
        /// </summary>
        public async Task MoveAsync(Entity entity, LocationPlacement placement)
        {
            if (IsBoundToLocation(entity))
            {
                throw new InvalidOperationException($"Entity '{entity.Id}' is bound to its location and cannot move to location '{placement.Location.name}'.");
            }
            if (!_movingEntityIds.Add(entity.Id))
            {
                throw new InvalidOperationException($"Entity '{entity.Id}' is already moving to another location.");
            }

            var destinationId = placement.Location.Id;
            ChangePendingArrivals(destinationId, 1);
            try
            {
                var location = await EnsureLoadedAsync(placement.Location);
                if (!_entityRepository.Contains(entity.Id))
                {
                    return;
                }

                Place(entity, location, placement);
                if (entity.TryGetModule<SpatialModule>(out var spatialModule))
                {
                    entity.Publish(new EntityRepositionRequest(spatialModule.Position));
                }
            }
            finally
            {
                _movingEntityIds.Remove(entity.Id);
                ChangePendingArrivals(destinationId, -1);
            }
        }

        private async Task<LoadedLocation> LoadAsync(LocationDefinition definition)
        {
            try
            {
                var slot = TakeFreeSlot();
                try
                {
                    var origin = new Vector2(slot * _locationConfig.LocationSpacing, 0f);
                    var location = await _sceneLoader.LoadAsync(definition, slot, origin);

                    _loadedLocations[definition.Id] = location;
                    _idleTimes[definition.Id] = 0f;
                    _globalEventBus.Publish(new LocationLoadedEvent(location));
                    return location;
                }
                catch
                {
                    _usedSlots.Remove(slot);
                    throw;
                }
            }
            finally
            {
                _loadingLocations.Remove(definition.Id);
            }
        }

        private int TakeFreeSlot()
        {
            var slot = 0;
            while (_usedSlots.Contains(slot))
            {
                slot++;
            }
            _usedSlots.Add(slot);
            return slot;
        }

        private void ChangePendingArrivals(string locationId, int change)
        {
            _pendingArrivals.TryGetValue(locationId, out var arrivals);
            arrivals += change;
            if (arrivals > 0)
            {
                _pendingArrivals[locationId] = arrivals;
            }
            else
            {
                _pendingArrivals.Remove(locationId);
            }
        }
    }

    public readonly struct LocationLoadedEvent : IGlobalEvent
    {
        public readonly LoadedLocation Location;

        public LocationLoadedEvent(LoadedLocation location)
        {
            Location = location;
        }
    }

    public readonly struct LocationUnloadedEvent : IGlobalEvent
    {
        public readonly LoadedLocation Location;

        public LocationUnloadedEvent(LoadedLocation location)
        {
            Location = location;
        }
    }

    public readonly struct EntityLocationChangedEvent : IGlobalEvent
    {
        public readonly Entity Entity;
        /// <summary>Null when the entity is placed for the first time.</summary>
        public readonly string FromLocationId;
        public readonly string ToLocationId;

        public EntityLocationChangedEvent(Entity entity, string fromLocationId, string toLocationId)
        {
            Entity = entity;
            FromLocationId = fromLocationId;
            ToLocationId = toLocationId;
        }
    }
}
