using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Shared;
using System.Collections.Generic;

namespace Assets._Game.Scripts.Infrastructure.Persistence
{
    public interface ISaveService
    {
        void FlushGameSave();
        bool TryLoadGameSave();
    }

    public interface IEntitySaveService
    {
        void SaveEntity(Entity entity);
        void LoadEntity(Entity entity);
    }

    /// <summary>
    /// Holds the game save of the active save slot while the game scene runs.
    /// </summary>
    public sealed class SaveService : ISaveService, IEntitySaveService
    {
        private readonly SaveSlotService _saveSlotService;
        private readonly EntityFactory _entityFactory;

        private GameSave _currentSave;

        public SaveService(
            SaveSlotService saveSlotService,
            EntityFactory entityFactory)
        {
            _saveSlotService = saveSlotService;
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
            if (!TryGetPersistenceKey(entity, out var persistenceKey))
            {
                return;
            }

            _currentSave.EntitySaves[persistenceKey] = _entityFactory.Save(entity);
        }

        public void LoadEntity(Entity entity)
        {
            if (!TryGetPersistenceKey(entity, out var persistenceKey))
            {
                return;
            }

            if (_currentSave.EntitySaves.TryGetValue(persistenceKey, out var entitySave))
            {
                _entityFactory.Apply(entity, entitySave);
            }
        }

        public void FlushGameSave()
        {
            _currentSave.Version = 1;
            _currentSave.SavedAtUtc = System.DateTime.UtcNow.Ticks;

            _saveSlotService.SaveActiveGameSave(_currentSave);
        }

        /// <summary>Returns false when the game save of the active save slot cannot be read.</summary>
        public bool TryLoadGameSave()
        {
            if (!_saveSlotService.TryLoadActiveGameSave(out var gameSave))
            {
                return false;
            }

            _currentSave = gameSave;
            if (_currentSave == null)
            {
                SLog.Info($"Save slot '{_saveSlotService.ActiveSaveSlotKey}' has no game save; starting a new game.");
                _currentSave = new GameSave
                {
                    EntitySaves = new(),
                    Version = 1,
                    SavedAtUtc = System.DateTime.UtcNow.Ticks
                };
                return true;
            }

            _currentSave.EntitySaves ??= new();
            return true;
        }

        private static bool TryGetPersistenceKey(Entity entity, out string persistenceKey)
        {
            persistenceKey = null;
            if (!entity.TryGetModule<PersistenceModule>(out var persistenceModule))
            {
                SLog.Warn($"Entity '{entity.Id}' of '{entity.Definition.name}' has no persistence module.");
                return false;
            }
            if (!persistenceModule.HasKey)
            {
                SLog.Error($"Entity '{entity.Id}' of '{entity.Definition.name}' has no persistence key.");
                return false;
            }

            persistenceKey = persistenceModule.PersistenceKey;
            return true;
        }
    }
}
