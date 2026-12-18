using Assets._Game.Scripts.Infrastructure.Configs;
using System;
using System.Collections.Generic;

namespace Assets._Game.Scripts.Infrastructure.Persistence
{
    /// <summary>
    /// Owns the save slots: which one the game session plays, their game saves and their summaries for the main menu.
    /// </summary>
    public sealed class SaveSlotService
    {
        private const string SaveSlotSummariesKey = "SaveSlots";

        private readonly SaveRepository _saveRepository;
        private readonly string[] _saveSlotKeys;
        private readonly Dictionary<string, SaveSlotSummary> _saveSlotSummaries;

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

            _saveSlotSummaries = _saveRepository.Load<Dictionary<string, SaveSlotSummary>>(SaveSlotSummariesKey) ?? new();
        }

        public IReadOnlyList<SaveSlot> GetSaveSlots()
        {
            var saveSlots = new SaveSlot[_saveSlotKeys.Length];
            for (int i = 0; i < _saveSlotKeys.Length; i++)
            {
                saveSlots[i] = GetSaveSlot(_saveSlotKeys[i]);
            }
            return saveSlots;
        }

        public bool TryGetMostRecentSaveSlot(out string saveSlotKey)
        {
            saveSlotKey = null;
            var mostRecentSavedAtUtc = long.MinValue;
            for (int i = 0; i < _saveSlotKeys.Length; i++)
            {
                var saveSlot = GetSaveSlot(_saveSlotKeys[i]);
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
            _saveSlotSummaries.Remove(saveSlotKey);
            _saveRepository.Save(SaveSlotSummariesKey, _saveSlotSummaries);
            SaveSlotsChanged?.Invoke();
        }

        public GameSave LoadActiveGameSave()
        {
            return _saveRepository.Load<GameSave>(ActiveSaveSlotKey);
        }

        public void SaveActiveGameSave(GameSave gameSave)
        {
            _saveRepository.Save(ActiveSaveSlotKey, gameSave);
            _saveSlotSummaries[ActiveSaveSlotKey] = new SaveSlotSummary { SavedAtUtc = gameSave.SavedAtUtc };
            _saveRepository.Save(SaveSlotSummariesKey, _saveSlotSummaries);
            SaveSlotsChanged?.Invoke();
        }

        private SaveSlot GetSaveSlot(string saveSlotKey)
        {
            var savedAtUtc = _saveSlotSummaries.TryGetValue(saveSlotKey, out var summary) ? summary.SavedAtUtc : 0;
            return new SaveSlot(saveSlotKey, _saveRepository.Exists(saveSlotKey), savedAtUtc);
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
        public readonly bool IsUsed;
        /// <summary>UTC ticks of the last save, or 0 when the slot has no summary.</summary>
        public readonly long SavedAtUtc;

        public SaveSlot(string key, bool isUsed, long savedAtUtc)
        {
            Key = key;
            IsUsed = isUsed;
            SavedAtUtc = savedAtUtc;
        }
    }

    public sealed class SaveSlotSummary
    {
        public long SavedAtUtc;
    }
}
