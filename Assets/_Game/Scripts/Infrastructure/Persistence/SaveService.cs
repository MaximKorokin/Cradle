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
            if (!TryGetPersistenceKey(entity, "save", out var persistenceKey))
            {
                return;
            }

            _currentSave.EntitySaves[persistenceKey] = _entityFactory.Save(entity);
        }

        public void LoadEntity(Entity entity)
        {
            if (!TryGetPersistenceKey(entity, "load", out var persistenceKey))
            {
                return;
            }

            if (_currentSave.EntitySaves.TryGetValue(persistenceKey, out var entitySave))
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

        private static bool TryGetPersistenceKey(Entity entity, string operation, out string persistenceKey)
        {
            persistenceKey = null;
            if (!entity.TryGetModule<PersistenceModule>(out var persistenceModule))
            {
                SLog.Warn($"Cannot {operation} entity '{entity.Id}' of '{entity.Definition.name}': it has no persistence module.");
                return false;
            }
            if (!persistenceModule.HasKey)
            {
                SLog.Error($"Cannot {operation} entity '{entity.Id}' of '{entity.Definition.name}': it has no persistence key.");
                return false;
            }

            persistenceKey = persistenceModule.PersistenceKey;
            return true;
        }
    }
}
