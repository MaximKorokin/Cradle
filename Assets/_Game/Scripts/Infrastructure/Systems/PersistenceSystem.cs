using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Locations;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class PersistenceSystem : EntitySystemBase
    {
        private readonly SaveService _saveService;
        private readonly NewGameConfig _newGameConfig;
        private readonly PlayerContext _playerContext;

        protected override EntityQuery EntityQuery { get; } =
            new EntityQuery(
                requiredModules: new[] { typeof(PersistenceModule) }
            );

        public PersistenceSystem(
            IGlobalEventBus globalEventBus,
            EntityRepository repository,
            SaveService saveService,
            NewGameConfig newGameConfig,
            PlayerContext playerContext) : base(globalEventBus, repository)
        {
            _saveService = saveService;
            _newGameConfig = newGameConfig;
            _playerContext = playerContext;

            TrackGlobalEvent<SaveGameRequest>(OnSaveGameRequested);
            TrackGlobalEvent<LoadGameRequest>(OnLoadGameRequested);
            TrackEntityAdded(LoadEntity);
        }

        private void LoadEntity(Entity entity)
        {
            if (!EntityQuery.Match(entity)) return;

            _saveService.LoadEntity(entity);
        }

        protected override void OnEntityRemoved(Entity entity)
        {
            base.OnEntityRemoved(entity);

            if (!EntityQuery.Match(entity)) return;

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

            GlobalEventBus.Publish(new SpawnEntityRequest(
                _newGameConfig.PlayerEntityDefinition,
                _newGameConfig.LocationTransitionDefinition.TransitionData.LocationDefinition.Id,
                null,
                new IEntityPreInitializer[] { new OriginEntityPreInitializer("", OriginType.Root) },
                new IEntityPostInitializer[] { new PlayerEntityPostInitializer(_playerContext) }));

            GlobalEventBus.Publish(new GameLoadedEvent(r.SaveName));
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
