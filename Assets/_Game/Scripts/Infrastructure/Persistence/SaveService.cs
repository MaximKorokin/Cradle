using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Shared;
using Assets._Game.Scripts.UI.Windows;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Persistence
{
    public interface ISaveService
    {
        EntitySave GetEntitySave(Entity entity);
        void FlushGameSave(string saveName);
        void LoadGameSave(string saveName);
        void ResetGameSave();
    }

    public interface IEntitySaveService
    {
        void SaveEntity(Entity entity);
        void LoadEntity(Entity entity);
    }

    public interface IWindowsSaveService
    {
        void SaveWindow(WindowId windowId, Vector2 position);
        Vector2? LoadWindow(WindowId windowId);
        void ResetWindowSaves();
    }

    public sealed class SaveService : ISaveService, IEntitySaveService, IWindowsSaveService
    {
        private const string DefaultSaveKey = "Save_0";

        private readonly GameSaveRepository _gameSaveRepository;
        private readonly EntityFactory _entityFactory;

        private GameSave _currentSave;
        private string _currentSaveName = DefaultSaveKey;

        public SaveService(
            GameSaveRepository gameSaveRepository,
            EntityFactory entityFactory)
        {
            _gameSaveRepository = gameSaveRepository;
            _entityFactory = entityFactory;
        }

        public EntitySave GetEntitySave(Entity entity)
        {
            var persistenceModule = entity.GetModule<PersistenceModule>();
            if (!persistenceModule.HasKey)
            {
                SLog.Error($"Entity '{entity.Id}' of '{entity.Definition.name}' has no persistence key; its saved state is not loaded.");
                return null;
            }

            if (_currentSave.EntitySaves.TryGetValue(persistenceModule.PersistenceKey, out var entitySave))
            {
                return entitySave;
            }
            return null;
        }

        /// <summary>Records of entities that exist independently of any location, such as the player.</summary>
        public IReadOnlyList<KeyValuePair<string, EntitySave>> GetRootEntitySaves()
        {
            var rootSaves = new List<KeyValuePair<string, EntitySave>>();
            if (_currentSave?.EntitySaves == null)
            {
                return rootSaves;
            }

            foreach (var entitySave in _currentSave.EntitySaves)
            {
                if (entitySave.Value?.OriginSave != null && entitySave.Value.OriginSave.OriginType == OriginType.Root)
                {
                    rootSaves.Add(entitySave);
                }
            }
            return rootSaves;
        }

        public void SaveEntity(Entity entity)
        {
            var persistenceModule = entity.GetModule<PersistenceModule>();
            if (!persistenceModule.HasKey)
            {
                SLog.Error($"Entity '{entity.Id}' of '{entity.Definition.name}' has no persistence key; its state is not saved.");
                return;
            }

            _currentSave.EntitySaves[persistenceModule.PersistenceKey] = _entityFactory.Save(entity);
        }

        public void LoadEntity(Entity entity)
        {
            var entitySave = GetEntitySave(entity);
            if (entitySave != null)
            {
                _entityFactory.Apply(entity, entitySave);
            }
        }

        public void FlushGameSave(string saveName)
        {
            if (string.IsNullOrWhiteSpace(saveName))
            {
                saveName = DefaultSaveKey;
            }

            _currentSave.Version = 1;
            _currentSave.SavedAtUtc = System.DateTime.UtcNow.Ticks;

            _gameSaveRepository.Save(saveName, _currentSave);
        }

        public void LoadGameSave(string saveName)
        {
            if (string.IsNullOrWhiteSpace(saveName))
            {
                saveName = DefaultSaveKey;
            }
            _currentSaveName = saveName;

            _currentSave = _gameSaveRepository.Load(saveName);
            if (_currentSave == null)
            {
                SLog.Info("No save found, starting new game.");
                _currentSave = new GameSave
                {
                    EntitySaves = new(),
                    WindowSaves = new(),
                    Version = 1,
                    SavedAtUtc = System.DateTime.UtcNow.Ticks
                };
                return;
            }

            _currentSave.EntitySaves ??= new();
            _currentSave.WindowSaves ??= new();
        }

        public void ResetGameSave()
        {
            // Window positions are layout, not progress, so the reset save keeps them
            _currentSave = new GameSave
            {
                EntitySaves = new(),
                WindowSaves = _currentSave?.WindowSaves ?? new(),
                Version = 1,
                SavedAtUtc = System.DateTime.UtcNow.Ticks
            };
            _gameSaveRepository.Save(_currentSaveName, _currentSave);
        }

        public void SaveWindow(WindowId windowId, Vector2 position)
        {
            _currentSave.WindowSaves ??= new();
            _currentSave.WindowSaves[windowId] = new WindowSave
            {
                WindowId = windowId,
                Position = position
            };
        }

        public Vector2? LoadWindow(WindowId windowId)
        {
            if (_currentSave != null && _currentSave.WindowSaves != null && _currentSave.WindowSaves.TryGetValue(windowId, out var windowSave))
            {
                return windowSave.Position;
            }
            return null;
        }

        public void ResetWindowSaves()
        {
            _currentSave.WindowSaves = new();
        }
    }
}
