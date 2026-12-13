using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Shared;
using Assets._Game.Scripts.Shared.Extensions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets._Game.Scripts.Locations
{
    public interface ILocationRegistry
    {
        bool TryGetLoaded(string locationId, out LocationInstance location);
    }

    /// <summary>
    /// Keeps several locations loaded at once, each in its own slot along the X axis,
    /// and places and moves entities between them. A location without unbound entities
    /// unloads after <see cref="LocationConfig.UnloadDelay"/> together with its bound entities.
    /// An entity counts as being in a location from the moment <see cref="PlaceEntity"/> puts it there
    /// until it is placed in another location or leaves the entity repository.
    /// </summary>
    public sealed class WorldLocationService : ILocationRegistry, ISystem, ITickSystem, IDisposable
    {
        private readonly IGlobalEventBus _globalEventBus;
        private readonly EntityRepository _entityRepository;
        private readonly ILocationSceneLoader _sceneLoader;
        private readonly LocationConfig _locationConfig;

        private readonly Dictionary<string, LocationRecord> _loadedLocations = new();
        private readonly Dictionary<string, Task<LocationInstance>> _loadingLocations = new();
        private readonly Dictionary<string, Task> _unloadingLocations = new();
        private readonly HashSet<int> _usedSlots = new();
        private readonly HashSet<string> _movingEntityIds = new();
        private readonly List<LocationRecord> _expiredLocations = new();
        private readonly List<Entity> _entityBuffer = new();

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

            _entityRepository.Removed += OnEntityRemoved;
        }

        public void Tick(float delta)
        {
            _expiredLocations.Clear();
            foreach (var record in _loadedLocations.Values)
            {
                record.IdleTime = record.HasUnboundEntities ? 0f : record.IdleTime + delta;
                if (record.IdleTime >= _locationConfig.UnloadDelay)
                {
                    _expiredLocations.Add(record);
                }
            }

            for (int i = 0; i < _expiredLocations.Count; i++)
            {
                BeginUnload(_expiredLocations[i]);
            }
        }

        public bool TryGetLoaded(string locationId, out LocationInstance location)
        {
            if (locationId == null)
            {
                location = null;
                return false;
            }

            if (_loadedLocations.TryGetValue(locationId, out var record))
            {
                location = record.Location;
                return true;
            }

            location = null;
            return false;
        }

        public Task<LocationInstance> EnsureLoadedAsync(LocationDefinition definition)
        {
            if (_loadedLocations.TryGetValue(definition.Id, out var record))
            {
                return Task.FromResult(record.Location);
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

        public void PlaceEntity(Entity entity, LocationInstance location, LocationPlacement placement)
        {
            var toLocationId = location.Definition.Id;
            if (!_loadedLocations.TryGetValue(toLocationId, out var toRecord) || toRecord.Location != location)
            {
                throw new InvalidOperationException($"Entity '{entity.Id}' cannot be placed: the given location '{location.Definition.name}' in slot {location.Slot} is not the loaded one.");
            }

            var worldPosition = location.GetWorldPosition(placement);
            var locationModule = entity.GetModule<LocationModule>();
            var fromLocationId = locationModule.CurrentLocationId;

            if (fromLocationId != null && _loadedLocations.TryGetValue(fromLocationId, out var fromRecord))
            {
                fromRecord.Remove(entity);
            }
            toRecord.Add(entity);

            locationModule.SetCurrentLocation(toLocationId);
            if (entity.TryGetModule<SpatialModule>(out var spatialModule))
            {
                spatialModule.SynchronizePosition(worldPosition);
            }
            _globalEventBus.Publish(new EntityLocationChangedEvent(entity, fromLocationId, toLocationId));
        }

        /// <summary>
        /// Loads the destination if needed and teleports the entity there. Fails for an entity bound to its location,
        /// for an entity that is already moving and when the destination cannot be loaded; the entity then stays where it was.
        /// </summary>
        public async Task MoveEntityAsync(Entity entity, LocationPlacement placement)
        {
            if (entity.IsBoundToLocation())
            {
                throw new InvalidOperationException($"Entity '{entity.Id}' is bound to its location and cannot move to location '{placement.Location.name}'.");
            }
            if (!_movingEntityIds.Add(entity.Id))
            {
                throw new InvalidOperationException($"Entity '{entity.Id}' is already moving to another location.");
            }

            try
            {
                var location = await EnsureLoadedAsync(placement.Location);
                if (!_entityRepository.Contains(entity.Id))
                {
                    return;
                }

                PlaceEntity(entity, location, placement);
                if (entity.TryGetModule<SpatialModule>(out var spatialModule))
                {
                    entity.Publish(new EntityRepositionRequest(spatialModule.Position));
                }
            }
            finally
            {
                _movingEntityIds.Remove(entity.Id);
            }
        }

        public void Dispose()
        {
            _entityRepository.Removed -= OnEntityRemoved;
        }

        private void OnEntityRemoved(Entity entity)
        {
            if (entity.TryGetModule<LocationModule>(out var locationModule)
                && locationModule.CurrentLocationId != null
                && _loadedLocations.TryGetValue(locationModule.CurrentLocationId, out var record))
            {
                record.Remove(entity);
            }
        }

        private async Task<LocationInstance> LoadAsync(LocationDefinition definition)
        {
            try
            {
                if (_unloadingLocations.TryGetValue(definition.Id, out var unloading))
                {
                    await unloading;
                }

                var slot = TakeFreeSlot();
                try
                {
                    var origin = new Vector2(slot * _locationConfig.LocationSpacing, 0f);
                    var location = await _sceneLoader.LoadAsync(definition, slot, origin);

                    _loadedLocations[definition.Id] = new LocationRecord(location);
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

        /// <summary>
        /// Despawns the entities of the location while it is registered, so their despawn
        /// handling can resolve it; then unregisters it and unloads its scene.
        /// </summary>
        private void BeginUnload(LocationRecord record)
        {
            var location = record.Location;
            var locationId = location.Definition.Id;

            // Despawning removes entities from the record, so the loop runs over a copy
            _entityBuffer.Clear();
            record.CopyEntitiesTo(_entityBuffer);
            for (int i = 0; i < _entityBuffer.Count; i++)
            {
                _globalEventBus.Publish(new DespawnEntityRequest(_entityBuffer[i]));
            }
            _entityBuffer.Clear();

            WarnAboutEntitiesLeftIn(record);
            _loadedLocations.Remove(locationId);

            var unload = UnloadAsync(location);
            // An unload that finished inside the call has already removed its entry
            if (!unload.IsCompleted)
            {
                _unloadingLocations[locationId] = unload;
            }
        }

        /// <summary>
        /// Warns about the entities that are still in the record after the despawn requests of its unload,
        /// such as an entity placed in the location during those despawns.
        /// </summary>
        private void WarnAboutEntitiesLeftIn(LocationRecord record)
        {
            _entityBuffer.Clear();
            record.CopyEntitiesTo(_entityBuffer);
            for (int i = 0; i < _entityBuffer.Count; i++)
            {
                SLog.Warn($"Entity '{_entityBuffer[i].Id}' is left in location '{record.Location.Definition.name}' when the location unloads.");
            }
            _entityBuffer.Clear();
        }

        private async Task UnloadAsync(LocationInstance location)
        {
            try
            {
                await _sceneLoader.UnloadAsync(location);
                _usedSlots.Remove(location.Slot);
            }
            catch (Exception exception)
            {
                // The slot stays taken: a scene that failed to unload may still occupy it
                SLog.Exception(exception);
            }
            finally
            {
                _unloadingLocations.Remove(location.Definition.Id);
                _globalEventBus.Publish(new LocationUnloadedEvent(location));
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

        private sealed class LocationRecord
        {
            private readonly HashSet<Entity> _entities = new();
            private readonly HashSet<Entity> _unboundEntities = new();

            public LocationInstance Location { get; }
            public float IdleTime { get; set; }
            public bool HasUnboundEntities => _unboundEntities.Count > 0;

            public LocationRecord(LocationInstance location)
            {
                Location = location;
            }

            public void Add(Entity entity)
            {
                _entities.Add(entity);
                if (!entity.IsBoundToLocation())
                {
                    _unboundEntities.Add(entity);
                }
            }

            public void Remove(Entity entity)
            {
                _entities.Remove(entity);
                _unboundEntities.Remove(entity);
            }

            public void CopyEntitiesTo(List<Entity> entities)
            {
                foreach (var entity in _entities)
                {
                    entities.Add(entity);
                }
            }
        }
    }

    public readonly struct LocationLoadedEvent : IGlobalEvent
    {
        public readonly LocationInstance Location;

        public LocationLoadedEvent(LocationInstance location)
        {
            Location = location;
        }
    }

    public readonly struct LocationUnloadedEvent : IGlobalEvent
    {
        public readonly LocationInstance Location;

        public LocationUnloadedEvent(LocationInstance location)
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
