using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Tests.EditMode.Items;
using System;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Persistence
{
    /// <summary>
    /// In-memory save storage with a save slots config, for tests of code that reads or writes save slots.
    /// </summary>
    public sealed class SaveSlotTestContext : IDisposable
    {
        private readonly SaveSlotsConfig _saveSlotsConfig;

        public SaveSlotTestContext(int saveSlotCount)
        {
            Storage = new InMemorySaveStorage();
            Repository = new SaveRepository(Storage, new JsonSaveSerializer());
            _saveSlotsConfig = ScriptableObject.CreateInstance<SaveSlotsConfig>();
            ItemTestContext.SetAutoProperty(_saveSlotsConfig, nameof(SaveSlotsConfig.SaveSlotCount), saveSlotCount);
        }

        public InMemorySaveStorage Storage { get; }

        public SaveRepository Repository { get; }

        public SaveSlotService CreateSaveSlotService()
        {
            return new SaveSlotService(Repository, _saveSlotsConfig);
        }

        public void Dispose()
        {
            UnityEngine.Object.DestroyImmediate(_saveSlotsConfig);
        }
    }
}
