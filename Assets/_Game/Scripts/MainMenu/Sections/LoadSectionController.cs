using Assets._Game.Scripts.Infrastructure.App;
using Assets._Game.Scripts.Infrastructure.Persistence;
using System;
using System.Collections.Generic;
using VContainer.Unity;

namespace Assets._Game.Scripts.MainMenu.Sections
{
    public sealed class LoadSectionController : IStartable, IDisposable
    {
        private readonly LoadSection _loadSection;
        private readonly DialogPanel _dialogPanel;
        private readonly SaveSlotService _saveSlotService;
        private readonly SceneFlowService _sceneFlowService;

        private readonly List<SaveSlotWidget> _saveSlotWidgets = new();

        public LoadSectionController(
            LoadSection loadSection,
            DialogPanel dialogPanel,
            SaveSlotService saveSlotService,
            SceneFlowService sceneFlowService)
        {
            _loadSection = loadSection;
            _dialogPanel = dialogPanel;
            _saveSlotService = saveSlotService;
            _sceneFlowService = sceneFlowService;
        }

        public void Start()
        {
            foreach (var saveSlot in _saveSlotService.GetSaveSlots())
            {
                var saveSlotKey = saveSlot.Key;
                var saveSlotName = GetSaveSlotName(saveSlot);
                var saveSlotWidget = _loadSection.CreateSaveSlotWidget();
                saveSlotWidget.PlayButtonClicked += () => OnPlayButtonClicked(saveSlotKey);
                saveSlotWidget.DeleteButtonClicked += () => OnDeleteButtonClicked(saveSlotKey, saveSlotName);
                _saveSlotWidgets.Add(saveSlotWidget);
            }
            RenderSaveSlotWidgets();

            _saveSlotService.SaveSlotsChanged += OnSaveSlotsChanged;
        }

        public void Dispose()
        {
            _saveSlotService.SaveSlotsChanged -= OnSaveSlotsChanged;
        }

        private void OnPlayButtonClicked(string saveSlotKey)
        {
            _sceneFlowService.LoadGame(saveSlotKey);
        }

        private void OnDeleteButtonClicked(string saveSlotKey, string saveSlotName)
        {
            _dialogPanel.ShowConfirmation(
                "Delete Save",
                $"Delete {saveSlotName}? Its progress will be lost.",
                () => _saveSlotService.DeleteSaveSlot(saveSlotKey));
        }

        private void OnSaveSlotsChanged()
        {
            RenderSaveSlotWidgets();
        }

        private void RenderSaveSlotWidgets()
        {
            var saveSlots = _saveSlotService.GetSaveSlots();
            for (int i = 0; i < _saveSlotWidgets.Count; i++)
            {
                _saveSlotWidgets[i].Render($"{GetSaveSlotName(saveSlots[i])}: {FormatSaveSlotState(saveSlots[i])}", saveSlots[i].IsUsed);
            }
        }

        private static string GetSaveSlotName(SaveSlot saveSlot)
        {
            return $"Save Slot {saveSlot.Number}";
        }

        private static string FormatSaveSlotState(SaveSlot saveSlot)
        {
            if (!saveSlot.IsUsed)
            {
                return "Empty";
            }
            return new DateTime(saveSlot.SavedAtUtc, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        }
    }
}
