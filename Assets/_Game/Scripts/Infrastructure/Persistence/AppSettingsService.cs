using Assets._Game.Scripts.Infrastructure.Persistence.DataTypes;
using Assets._Game.Scripts.UI.Windows;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Persistence
{
    public interface IWindowsSaveService
    {
        void SaveWindow(WindowId windowId, Vector2 position);
        Vector2? LoadWindow(WindowId windowId);
        void ResetWindowSaves();
    }

    /// <summary>
    /// Owns the settings shared by all save slots and writes them to storage on every change.
    /// </summary>
    public sealed class AppSettingsService : IWindowsSaveService
    {
        private const string AppSettingsKey = "AppSettings";

        private readonly SaveRepository _saveRepository;
        private readonly AppSettings _appSettings;

        public AppSettingsService(SaveRepository saveRepository)
        {
            _saveRepository = saveRepository;

            _appSettings = _saveRepository.Load<AppSettings>(AppSettingsKey) ?? new AppSettings();
            _appSettings.WindowPositions ??= new();
        }

        public void SaveWindow(WindowId windowId, Vector2 position)
        {
            _appSettings.WindowPositions[windowId] = position;
            SaveAppSettings();
        }

        public Vector2? LoadWindow(WindowId windowId)
        {
            if (_appSettings.WindowPositions.TryGetValue(windowId, out var position))
            {
                return position;
            }
            return null;
        }

        public void ResetWindowSaves()
        {
            _appSettings.WindowPositions.Clear();
            SaveAppSettings();
        }

        private void SaveAppSettings()
        {
            _saveRepository.Save(AppSettingsKey, _appSettings);
        }
    }

    public sealed class AppSettings
    {
        public Dictionary<WindowId, SerializableVector2> WindowPositions;
    }
}
