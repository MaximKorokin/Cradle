using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Shared;
using System;
using System.Collections.Generic;

namespace Assets._Game.Scripts.Infrastructure.Persistence
{
    /// <summary>
    /// Owns the save slots: which one the game session plays and the game save stored in each of them.
    /// </summary>
    public sealed class SaveSlotService
    {
        private readonly SaveRepository _saveRepository;
        private readonly string[] _saveSlotKeys;

        public event Action SaveSlotsChanged;

        public string ActiveSaveSlotKey { get; private set; }

        public SaveSlotService(
            SaveRepository saveRepository,
            SaveSlotsConfig saveSlotsConfig)
        {
            _saveRepository = saveRepository;

            if (saveSlotsConfig.SaveSlotCount < 1)
            {
                throw new InvalidOperationException($"Save slot count in {nameof(SaveSlotsConfig)} is {saveSlotsConfig.SaveSlotCount}; at least one save slot is required.");
            }
            _saveSlotKeys = new string[saveSlotsConfig.SaveSlotCount];
            for (int i = 0; i < _saveSlotKeys.Length; i++)
            {
                _saveSlotKeys[i] = $"Save_{i}";
            }
            ActiveSaveSlotKey = _saveSlotKeys[0];
        }

        public IReadOnlyList<SaveSlot> GetSaveSlots()
        {
            var saveSlots = new SaveSlot[_saveSlotKeys.Length];
            for (int i = 0; i < _saveSlotKeys.Length; i++)
            {
                saveSlots[i] = GetSaveSlot(i);
            }
            return saveSlots;
        }

        public bool TryGetMostRecentSaveSlot(out string saveSlotKey)
        {
            saveSlotKey = null;
            var mostRecentSavedAtUtc = long.MinValue;
            for (int i = 0; i < _saveSlotKeys.Length; i++)
            {
                var saveSlot = GetSaveSlot(i);
                if (saveSlot.IsUsed && saveSlot.SavedAtUtc > mostRecentSavedAtUtc)
                {
                    saveSlotKey = saveSlot.Key;
                    mostRecentSavedAtUtc = saveSlot.SavedAtUtc;
                }
            }
            return saveSlotKey != null;
        }

        public void SelectSaveSlot(string saveSlotKey)
        {
            ThrowIfUnknown(saveSlotKey);
            ActiveSaveSlotKey = saveSlotKey;
        }

        public void DeleteSaveSlot(string saveSlotKey)
        {
            ThrowIfUnknown(saveSlotKey);
            _saveRepository.Delete(saveSlotKey);
            SaveSlotsChanged?.Invoke();
        }

        public GameSave LoadActiveGameSave()
        {
            return LoadGameSave(ActiveSaveSlotKey);
        }

        public void SaveActiveGameSave(GameSave gameSave)
        {
            _saveRepository.Save(ActiveSaveSlotKey, gameSave);
            SaveSlotsChanged?.Invoke();
        }

        private SaveSlot GetSaveSlot(int index)
        {
            var saveSlotKey = _saveSlotKeys[index];
            var gameSave = LoadGameSave(saveSlotKey);
            return new SaveSlot(saveSlotKey, index + 1, gameSave != null, gameSave?.SavedAtUtc ?? 0);
        }

        private GameSave LoadGameSave(string saveSlotKey)
        {
            try
            {
                return _saveRepository.Load<GameSave>(saveSlotKey);
            }
            catch (Exception exception)
            {
                SLog.Warn($"Game save in save slot '{saveSlotKey}' cannot be read and is deleted: {exception.Message}");
                _saveRepository.Delete(saveSlotKey);
                return null;
            }
        }

        private void ThrowIfUnknown(string saveSlotKey)
        {
            if (Array.IndexOf(_saveSlotKeys, saveSlotKey) < 0)
            {
                throw new ArgumentException($"Save slot '{saveSlotKey}' is not one of the {_saveSlotKeys.Length} configured save slots.");
            }
        }
    }

    public readonly struct SaveSlot
    {
        public readonly string Key;
        /// <summary>1-based position of the slot, as players see it.</summary>
        public readonly int Number;
        public readonly bool IsUsed;
        /// <summary>UTC ticks of the last save, or 0 for an empty slot.</summary>
        public readonly long SavedAtUtc;

        public SaveSlot(string key, int number, bool isUsed, long savedAtUtc)
        {
            Key = key;
            Number = number;
            IsUsed = isUsed;
            SavedAtUtc = savedAtUtc;
        }
    }
}
