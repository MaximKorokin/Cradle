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
        private readonly ConfirmationPanel _confirmationPanel;
        private readonly SaveSlotService _saveSlotService;
        private readonly SceneFlowService _sceneFlowService;

        private readonly List<SaveSlotWidget> _saveSlotWidgets = new();

        public LoadSectionController(
            LoadSection loadSection,
            ConfirmationPanel confirmationPanel,
            SaveSlotService saveSlotService,
            SceneFlowService sceneFlowService)
        {
            _loadSection = loadSection;
            _confirmationPanel = confirmationPanel;
            _saveSlotService = saveSlotService;
            _sceneFlowService = sceneFlowService;
        }

        public void Start()
        {
            var saveSlots = _saveSlotService.GetSaveSlots();
            for (int i = 0; i < saveSlots.Count; i++)
            {
                var saveSlotKey = saveSlots[i].Key;
                var saveSlotNumber = i + 1;
                var saveSlotWidget = _loadSection.CreateSaveSlotWidget();
                saveSlotWidget.PlayButtonClicked += () => OnPlayButtonClicked(saveSlotKey);
                saveSlotWidget.DeleteButtonClicked += () => OnDeleteButtonClicked(saveSlotKey, saveSlotNumber);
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

        private void OnDeleteButtonClicked(string saveSlotKey, int saveSlotNumber)
        {
            _confirmationPanel.Show(
                "Delete Save",
                $"Delete Save Slot {saveSlotNumber}? Its progress will be lost.",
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
                _saveSlotWidgets[i].Render($"Save Slot {i + 1}: {FormatSaveSlotState(saveSlots[i])}", saveSlots[i].IsUsed);
            }
        }

        private static string FormatSaveSlotState(SaveSlot saveSlot)
        {
            if (!saveSlot.IsUsed)
            {
                return "Empty";
            }
            if (saveSlot.SavedAtUtc == 0)
            {
                return "Saved";
            }
            return new DateTime(saveSlot.SavedAtUtc, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm");
        }
    }
}
