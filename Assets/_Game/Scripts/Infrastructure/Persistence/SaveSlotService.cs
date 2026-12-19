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
                var saveSlotKey = _saveSlotKeys[i];
                var state = SaveSlotState.Damaged;
                if (TryLoadGameSave(saveSlotKey, out var gameSave))
                {
                    state = gameSave == null ? SaveSlotState.Empty : SaveSlotState.Used;
                }
                saveSlots[i] = new SaveSlot(saveSlotKey, i + 1, state, gameSave?.SavedAtUtc ?? 0);
            }
            return saveSlots;
        }

        public bool TryGetMostRecentSaveSlot(out string saveSlotKey)
        {
            saveSlotKey = null;
            var mostRecentSavedAtUtc = long.MinValue;
            foreach (var saveSlot in GetSaveSlots())
            {
                if (saveSlot.State == SaveSlotState.Used && saveSlot.SavedAtUtc > mostRecentSavedAtUtc)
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

        /// <summary>
        /// Returns false when the active save slot holds a game save that cannot be read;
        /// <paramref name="gameSave"/> is null when the save slot is empty.
        /// </summary>
        public bool TryLoadActiveGameSave(out GameSave gameSave)
        {
            return TryLoadGameSave(ActiveSaveSlotKey, out gameSave);
        }

        public void SaveActiveGameSave(GameSave gameSave)
        {
            _saveRepository.Save(ActiveSaveSlotKey, gameSave);
            SaveSlotsChanged?.Invoke();
        }

        private bool TryLoadGameSave(string saveSlotKey, out GameSave gameSave)
        {
            try
            {
                gameSave = _saveRepository.Load<GameSave>(saveSlotKey);
                return true;
            }
            catch (Exception exception)
            {
                SLog.Warn($"Game save in save slot '{saveSlotKey}' cannot be read: {exception.Message}");
                gameSave = null;
                return false;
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

    public enum SaveSlotState
    {
        Empty,
        Used,
        /// <summary>Holds a game save that cannot be read.</summary>
        Damaged,
    }

    public readonly struct SaveSlot
    {
        public readonly string Key;
        /// <summary>1-based position of the slot, as players see it.</summary>
        public readonly int Number;
        public readonly SaveSlotState State;
        /// <summary>UTC ticks of the last save, or 0 when the slot is not used.</summary>
        public readonly long SavedAtUtc;

        public SaveSlot(string key, int number, SaveSlotState state, long savedAtUtc)
        {
            Key = key;
            Number = number;
            State = state;
            SavedAtUtc = savedAtUtc;
        }
    }
}
