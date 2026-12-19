using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Shared;
using Assets._Game.Scripts.Shared.Extensions;
using Assets._Game.Scripts.Shared.Utils;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class PersistenceSystem : EntitySystemBase
    {
        private readonly SaveService _saveService;
        private readonly NewGameConfig _newGameConfig;
        private readonly PlayerContext _playerContext;
        private readonly EntityDefinitionCatalog _entityDefinitionCatalog;
        private readonly LocationCatalog _locationCatalog;

        private bool _canSaveGame;

        protected override EntityQuery EntityQuery { get; } =
            new EntityQuery(
                requiredModules: new[] { typeof(PersistenceModule) }
            );

        public PersistenceSystem(
            IGlobalEventBus globalEventBus,
            EntityRepository repository,
            SaveService saveService,
            NewGameConfig newGameConfig,
            PlayerContext playerContext,
            EntityDefinitionCatalog entityDefinitionCatalog,
            LocationCatalog locationCatalog) : base(globalEventBus, repository)
        {
            _saveService = saveService;
            _newGameConfig = newGameConfig;
            _playerContext = playerContext;
            _entityDefinitionCatalog = entityDefinitionCatalog;
            _locationCatalog = locationCatalog;

            TrackGlobalEvent<SaveGameRequest>(OnSaveGameRequested);
            TrackGlobalEvent<LoadGameRequest>(OnLoadGameRequested);
            TrackEntityAdded(LoadEntity);
        }

        private LocationPlacement NewGamePlacement => LocationPlacement.FromTransition(_newGameConfig.LocationTransitionDefinition.TransitionData);

        private void LoadEntity(Entity entity)
        {
            if (!EntityQuery.Match(entity))
            {
                return;
            }

            _saveService.LoadEntity(entity);
        }

        protected override void OnEntityRemoved(Entity entity)
        {
            base.OnEntityRemoved(entity);

            if (!EntityQuery.Match(entity))
            {
                return;
            }

            _saveService.SaveEntity(entity);
        }

        private void OnSaveGameRequested(SaveGameRequest r)
        {
            // Until every root entity has spawned, the live world is incomplete and would overwrite the stored save
            if (!_canSaveGame)
            {
                return;
            }

            IterateMatchingEntities(entity =>
            {
                _saveService.SaveEntity(entity);
            });

            _saveService.FlushGameSave();

            GlobalEventBus.Publish(new GameSavedEvent());
        }

        private void OnLoadGameRequested(LoadGameRequest r)
        {
            if (!_saveService.TryLoadGameSave())
            {
                GlobalEventBus.Publish(new GameLoadFailedEvent());
                return;
            }

            _ = StartGameAsync();
        }

        /// <summary>
        /// Spawns the root entities of the save one after another, then announces the loaded game,
        /// or the failed load when a root entity does not spawn.
        /// A save without usable root records starts a new game.
        /// </summary>
        private async Task StartGameAsync()
        {
            var allRootsSpawned = true;
            try
            {
                var rootSpawns = new List<(string PersistenceKey, EntityDefinition Definition, LocationPlacement Placement)>();
                foreach (var rootSave in _saveService.GetRootEntitySaves())
                {
                    if (!_entityDefinitionCatalog.TryGet(rootSave.Value.DefinitionId, out var definition))
                    {
                        SLog.Warn($"Save record '{rootSave.Key}' has unknown entity definition '{rootSave.Value.DefinitionId}'; skipping it.");
                        continue;
                    }
                    rootSpawns.Add((rootSave.Key, definition, GetSavedPlacement(rootSave.Value)));
                }

                if (rootSpawns.Count == 0)
                {
                    rootSpawns.Add((IdUtils.GenerateId(), _newGameConfig.PlayerEntityDefinition, NewGamePlacement));
                }

                foreach (var rootSpawn in rootSpawns)
                {
                    if (!await SpawnRootAsync(rootSpawn.PersistenceKey, rootSpawn.Definition, rootSpawn.Placement))
                    {
                        allRootsSpawned = false;
                    }
                }
            }
            catch (Exception exception)
            {
                SLog.Exception(exception);
                allRootsSpawned = false;
            }

            if (!allRootsSpawned)
            {
                GlobalEventBus.Publish(new GameLoadFailedEvent());
                return;
            }

            _canSaveGame = true;
            GlobalEventBus.Publish(new GameLoadedEvent());
        }

        private LocationPlacement GetSavedPlacement(EntitySave entitySave)
        {
            var locationSave = entitySave.LocationSave;
            if (locationSave == null || !_locationCatalog.TryGet(locationSave.LocationId, out var location))
            {
                return NewGamePlacement;
            }

            return new LocationPlacement(location, null, (Vector2)locationSave.Position);
        }

        /// <summary>A root entity that does not spawn at its saved place gets one more try at the new game location.</summary>
        private async Task<bool> SpawnRootAsync(string persistenceKey, EntityDefinition definition, LocationPlacement placement)
        {
            if (await SpawnRootAtAsync(persistenceKey, definition, placement) != null)
            {
                return true;
            }

            var newGamePlacement = NewGamePlacement;
            SLog.Warn($"Root entity '{definition.name}' did not spawn in location '{placement.Location.name}'; spawning it at the new game location '{newGamePlacement.Location.name}'.");
            if (await SpawnRootAtAsync(persistenceKey, definition, newGamePlacement) == null)
            {
                SLog.Error($"Root entity '{definition.name}' did not spawn at the new game location '{newGamePlacement.Location.name}' either.");
                return false;
            }
            return true;
        }

        private Task<Entity> SpawnRootAtAsync(string persistenceKey, EntityDefinition definition, LocationPlacement placement)
        {
            var preInitializers = new IEntityPreInitializer[]
            {
                new OriginEntityPreInitializer(string.Empty, OriginType.Root),
                new PersistenceKeyEntityPreInitializer(persistenceKey),
            };
            var postInitializers = definition == _newGameConfig.PlayerEntityDefinition
                ? new IEntityPostInitializer[] { new PlayerEntityPostInitializer(_playerContext) }
                : null;

            return GlobalEventBus.PublishAndWaitAsync<SpawnEntityRequest, Entity>(
                onSpawnCompleted => new SpawnEntityRequest(definition, placement, preInitializers, postInitializers, onSpawnCompleted));
        }
    }

    public readonly struct SaveGameRequest : IGlobalEvent
    {
    }

    public readonly struct LoadGameRequest : IGlobalEvent
    {
    }

    public readonly struct GameSavedEvent : IGlobalEvent
    {
    }

    public readonly struct GameLoadedEvent : IGlobalEvent
    {
    }

    public readonly struct GameLoadFailedEvent : IGlobalEvent
    {
    }
}
