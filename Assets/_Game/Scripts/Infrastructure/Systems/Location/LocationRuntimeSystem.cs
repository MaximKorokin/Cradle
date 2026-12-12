using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Locations.Markers;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Systems.Location
{
    public sealed class LocationRuntimeSystem : SystemBase, ILocationSystem, IStartSystem, ITickSystem
    {
        private readonly LocationDefinition _locationDefinition;
        private readonly EntityRepository _entityRepository;

        private readonly IReadOnlyList<EntitySpawnSpotRuntime> _entitySpawnSpots;

        public LocationRuntimeSystem(
            IGlobalEventBus globalEventBus,
            LocationDefinition locationDefinition,
            IReadOnlyList<EntitySpawnSpotRuntime> entitySpawnSpots,
            EntityRepository entityRepository) : base(globalEventBus)
        {
            _locationDefinition = locationDefinition;
            _entitySpawnSpots = entitySpawnSpots;
            _entityRepository = entityRepository;

            TrackGlobalEvent<EntityDiedEvent>(OnEntityDied);
            TrackGlobalEvent<LocationChangingEvent>(OnLocationChangingEvent);
        }

        public void Start()
        {
            IterateSpots(_entitySpawnSpots);
        }

        public void Tick(float delta)
        {
            IterateSpots(_entitySpawnSpots);
        }

        private void OnEntityDied(EntityDiedEvent e)
        {
            if (!e.Victim.TryGetModule<OriginModule>(out var originModule) || originModule.OriginType != OriginType.SpawnSpot) return;

            for (int i = 0; i < _entitySpawnSpots.Count; i++)
            {
                if (originModule.OriginId != _entitySpawnSpots[i].Id) continue;

                var spot = _entitySpawnSpots[i];
                spot.ReleaseSlot(e.Victim.Definition.Id, originModule.SpawnSlot);
                break;
            }
        }

        private void OnLocationChangingEvent(LocationChangingEvent e)
        {
            foreach (var entity in _entityRepository.All.ToArray())
            {
                // Disable and despawn all entities that are spawned on the current location
                if (entity.TryGetModule<OriginModule>(out var spawnSourceModule))
                {
                    if (_entitySpawnSpots.Any(s => s.Id == spawnSourceModule.OriginId))
                    {
                        RequestEntityDespawn(entity);
                    }
                }
                // Disable and despawn all loot
                if (entity.TryGetModule<LootItemModule>(out var lootItemModule))
                {
                    RequestEntityDespawn(entity);
                }
            }
        }

        private void RequestEntityDespawn(Entity entity)
        {
            GlobalEventBus.Publish(new DespawnEntityRequest(entity));
        }

        private void IterateSpots(IReadOnlyList<EntitySpawnSpotRuntime> spots)
        {
            for (int i = 0; i < spots.Count; i++)
            {
                var spot = spots[i];
                for (int j = 0; j < spot.EntityDefinitions.Count; j++)
                {
                    var entityDefinition = spot.EntityDefinitions[j];
                    var spawnAmount = spot.GetAvailableSpawnsAmount(entityDefinition.Id);
                    for (int k = 0; k < spawnAmount; k++)
                    {
                        if (!spot.TryReserveSlot(entityDefinition.Id, out var slot))
                        {
                            break;
                        }

                        GlobalEventBus.Publish(new SpawnEntityRequest(
                            entityDefinition,
                            _locationDefinition.Id,
                            GetSpawnPosition(spot.LocalCenter, spot.Radius),
                            new IEntityPreInitializer[] { new OriginEntityPreInitializer(spot.Id, OriginType.SpawnSpot, slot) }));
                    }
                }
            }
        }

        private static Vector2 GetSpawnPosition(Vector2 center, float radius)
        {
            return center + Random.insideUnitCircle * radius;
        }
    }
}
