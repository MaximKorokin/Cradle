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

        /// <summary>The save slots as the widgets show them, in widget order.</summary>
        private IReadOnlyList<SaveSlot> _shownSaveSlots;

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
            _shownSaveSlots = _saveSlotService.GetSaveSlots();
            _loadSection.CreateSaveSlotWidgets(_shownSaveSlots.Count);
            RenderSaveSlotWidgets();

            _loadSection.PlayButtonClicked += OnPlayButtonClicked;
            _loadSection.DeleteButtonClicked += OnDeleteButtonClicked;
            _saveSlotService.SaveSlotsChanged += OnSaveSlotsChanged;
        }

        public void Dispose()
        {
            _loadSection.PlayButtonClicked -= OnPlayButtonClicked;
            _loadSection.DeleteButtonClicked -= OnDeleteButtonClicked;
            _saveSlotService.SaveSlotsChanged -= OnSaveSlotsChanged;
        }

        private void OnPlayButtonClicked(int index)
        {
            _sceneFlowService.LoadGame(_shownSaveSlots[index].Key);
        }

        private void OnDeleteButtonClicked(int index)
        {
            var saveSlot = _shownSaveSlots[index];
            _dialogPanel.ShowConfirmation(
                "Delete Save",
                $"Delete {GetSaveSlotName(saveSlot)}? Its progress will be lost.",
                () => _saveSlotService.DeleteSaveSlot(saveSlot.Key));
        }

        private void OnSaveSlotsChanged()
        {
            _shownSaveSlots = _saveSlotService.GetSaveSlots();
            RenderSaveSlotWidgets();
        }

        private void RenderSaveSlotWidgets()
        {
            for (int i = 0; i < _shownSaveSlots.Count; i++)
            {
                var saveSlot = _shownSaveSlots[i];
                _loadSection.RenderSaveSlotWidget(
                    i,
                    $"{GetSaveSlotName(saveSlot)}: {FormatSaveSlotState(saveSlot)}",
                    saveSlot.State != SaveSlotState.Empty);
            }
        }

        private static string GetSaveSlotName(SaveSlot saveSlot)
        {
            return $"Save {saveSlot.Number}";
        }

        private static string FormatSaveSlotState(SaveSlot saveSlot)
        {
            switch (saveSlot.State)
            {
                case SaveSlotState.Empty:
                    return "Empty";
                case SaveSlotState.Damaged:
                    return "Damaged";
                default:
                    return new DateTime(saveSlot.SavedAtUtc, DateTimeKind.Utc).ToLocalTime().ToString("yyyy-MM-dd HH:mm");
            }
        }
    }
}
