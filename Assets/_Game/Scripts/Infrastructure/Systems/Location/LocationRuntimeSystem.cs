using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Locations.Markers;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Systems.Location
{
    /// <summary>
    /// Spawns the entities of the location spawn spots and respawns them after death.
    /// Spawning starts when the location service announces this location as loaded.
    /// </summary>
    public sealed class LocationRuntimeSystem : SystemBase, ILocationSystem, ITickSystem
    {
        private readonly LoadedLocation _location;
        private readonly IReadOnlyList<EntitySpawnSpotRuntime> _entitySpawnSpots;

        private bool _isLoaded;

        public LocationRuntimeSystem(
            IGlobalEventBus globalEventBus,
            LoadedLocation location,
            IReadOnlyList<EntitySpawnSpotRuntime> entitySpawnSpots) : base(globalEventBus)
        {
            _location = location;
            _entitySpawnSpots = entitySpawnSpots;

            TrackGlobalEvent<LocationLoadedEvent>(OnLocationLoaded);
            TrackGlobalEvent<EntityDiedEvent>(OnEntityDied);
        }

        public void Tick(float delta)
        {
            if (_isLoaded)
            {
                SpawnAvailable();
            }
        }

        private void OnLocationLoaded(LocationLoadedEvent e)
        {
            if (e.Location != _location)
            {
                return;
            }

            _isLoaded = true;
            SpawnAvailable();
        }

        private void OnEntityDied(EntityDiedEvent e)
        {
            if (!e.Victim.TryGetModule<OriginModule>(out var originModule) || originModule.OriginType != OriginType.SpawnSpot)
            {
                return;
            }

            for (int i = 0; i < _entitySpawnSpots.Count; i++)
            {
                if (originModule.OriginId == _entitySpawnSpots[i].Id)
                {
                    _entitySpawnSpots[i].ReleaseSlot(e.Victim.Definition.Id, originModule.SpawnSlot);
                    return;
                }
            }
        }

        private void SpawnAvailable()
        {
            for (int i = 0; i < _entitySpawnSpots.Count; i++)
            {
                var spot = _entitySpawnSpots[i];
                for (int j = 0; j < spot.EntityDefinitions.Count; j++)
                {
                    var entityDefinition = spot.EntityDefinitions[j];
                    while (spot.TryReserveSlot(entityDefinition.Id, out var slot))
                    {
                        // The key depends only on the spot and the slot, so a reloaded location finds the saved state of its entities
                        var persistenceKey = $"{_location.Definition.Id}/{spot.Id}/{entityDefinition.Id}/{slot}";
                        var localPosition = spot.LocalCenter + Random.insideUnitCircle * spot.Radius;

                        GlobalEventBus.Publish(new SpawnEntityRequest(
                            entityDefinition,
                            new LocationPlacement(_location.Definition, null, localPosition),
                            new IEntityPreInitializer[]
                            {
                                new OriginEntityPreInitializer(spot.Id, OriginType.SpawnSpot, slot),
                                new PersistenceKeyEntityPreInitializer(persistenceKey),
                            }));
                    }
                }
            }
        }
    }
}
