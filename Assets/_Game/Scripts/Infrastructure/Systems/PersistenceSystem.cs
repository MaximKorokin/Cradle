using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Shared;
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
        private readonly WorldLocationService _locationService;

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
            LocationCatalog locationCatalog,
            WorldLocationService locationService) : base(globalEventBus, repository)
        {
            _saveService = saveService;
            _newGameConfig = newGameConfig;
            _playerContext = playerContext;
            _entityDefinitionCatalog = entityDefinitionCatalog;
            _locationCatalog = locationCatalog;
            _locationService = locationService;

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
            IterateMatchingEntities(entity =>
            {
                _saveService.SaveEntity(entity);
            });

            _saveService.FlushGameSave(r.SaveName);

            GlobalEventBus.Publish(new GameSavedEvent(r.SaveName));
        }

        private void OnLoadGameRequested(LoadGameRequest r)
        {
            _saveService.LoadGameSave(r.SaveName);
            _ = StartGameAsync(r.SaveName);
        }

        /// <summary>
        /// Spawns the root entities of the save, each once its location is loaded, then announces the loaded game.
        /// A save without usable root records starts a new game.
        /// </summary>
        private async Task StartGameAsync(string saveName)
        {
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
                    rootSpawns.Add((null, _newGameConfig.PlayerEntityDefinition, NewGamePlacement));
                }

                foreach (var rootSpawn in rootSpawns)
                {
                    await SpawnRootAsync(rootSpawn.PersistenceKey, rootSpawn.Definition, rootSpawn.Placement);
                }
            }
            catch (Exception exception)
            {
                SLog.Exception(exception);
            }

            GlobalEventBus.Publish(new GameLoadedEvent(saveName));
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

        private async Task SpawnRootAsync(string persistenceKey, EntityDefinition definition, LocationPlacement placement)
        {
            try
            {
                await _locationService.EnsureLoadedAsync(placement.Location);
            }
            catch (Exception exception)
            {
                SLog.Error($"Location '{placement.Location.name}' of '{definition.name}' failed to load; placing it at the new game location: {exception.Message}");
                placement = NewGamePlacement;
                try
                {
                    await _locationService.EnsureLoadedAsync(placement.Location);
                }
                catch (Exception newGameException)
                {
                    SLog.Error($"'{definition.name}' is not spawned because new game location '{placement.Location.name}' failed to load: {newGameException.Message}");
                    return;
                }
            }

            var preInitializers = new List<IEntityPreInitializer> { new OriginEntityPreInitializer(string.Empty, OriginType.Root) };
            if (persistenceKey != null)
            {
                preInitializers.Add(new PersistenceKeyEntityPreInitializer(persistenceKey));
            }
            var postInitializers = definition == _newGameConfig.PlayerEntityDefinition
                ? new IEntityPostInitializer[] { new PlayerEntityPostInitializer(_playerContext) }
                : null;

            GlobalEventBus.Publish(new SpawnEntityRequest(definition, placement, preInitializers.ToArray(), postInitializers));
        }
    }

    public readonly struct SaveGameRequest : IGlobalEvent
    {
        public string SaveName { get; }

        public SaveGameRequest(string saveName)
        {
            SaveName = saveName;
        }
    }

    public readonly struct LoadGameRequest : IGlobalEvent
    {
        public string SaveName { get; }

        public LoadGameRequest(string saveName)
        {
            SaveName = saveName;
        }
    }

    public readonly struct GameSavedEvent : IGlobalEvent
    {
        public string SaveName { get; }

        public GameSavedEvent(string saveName)
        {
            SaveName = saveName;
        }
    }

    public readonly struct GameLoadedEvent : IGlobalEvent
    {
        public string SaveName { get; }

        public GameLoadedEvent(string saveName)
        {
            SaveName = saveName;
        }
    }
}
