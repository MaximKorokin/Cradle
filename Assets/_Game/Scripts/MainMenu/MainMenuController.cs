using Assets._Game.Scripts.Infrastructure.App;
using Assets._Game.Scripts.Infrastructure.Persistence;
using System;
using VContainer.Unity;

namespace Assets._Game.Scripts.MainMenu
{
    public sealed class MainMenuController : IStartable, IDisposable
    {
        private readonly MainMenuView _mainMenuView;
        private readonly DialogPanel _dialogPanel;
        private readonly SaveSlotService _saveSlotService;
        private readonly SceneFlowService _sceneFlowService;

        public MainMenuController(
            MainMenuView mainMenuView,
            DialogPanel dialogPanel,
            SaveSlotService saveSlotService,
            SceneFlowService sceneFlowService)
        {
            _mainMenuView = mainMenuView;
            _dialogPanel = dialogPanel;
            _saveSlotService = saveSlotService;
            _sceneFlowService = sceneFlowService;
        }

        public void Start()
        {
            _mainMenuView.ContinueButtonClicked += OnContinueButtonClicked;
            _mainMenuView.LoadButtonClicked += OnLoadButtonClicked;
            _mainMenuView.QuitButtonClicked += OnQuitButtonClicked;
            _saveSlotService.SaveSlotsChanged += OnSaveSlotsChanged;

            UpdateContinueButton();
            _mainMenuView.ShowSection(MainMenuSectionId.Load);

            if (_sceneFlowService.TryTakeMainMenuNotice(out var notice))
            {
                ShowNotice(notice);
            }
        }

        public void Dispose()
        {
            _mainMenuView.ContinueButtonClicked -= OnContinueButtonClicked;
            _mainMenuView.LoadButtonClicked -= OnLoadButtonClicked;
            _mainMenuView.QuitButtonClicked -= OnQuitButtonClicked;
            _saveSlotService.SaveSlotsChanged -= OnSaveSlotsChanged;
        }

        private void OnContinueButtonClicked()
        {
            if (_saveSlotService.TryGetMostRecentSaveSlot(out var saveSlotKey))
            {
                _sceneFlowService.LoadGame(saveSlotKey);
            }
        }

        private void OnLoadButtonClicked()
        {
            _mainMenuView.ShowSection(MainMenuSectionId.Load);
        }

        private void ShowNotice(MainMenuNotice notice)
        {
            switch (notice)
            {
                case MainMenuNotice.GameLoadFailed:
                    _dialogPanel.ShowMessage("Load Failed", "The save could not be loaded.");
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(notice), notice, "Main menu notice has no dialog text.");
            }
        }

        private void OnQuitButtonClicked()
        {
            _dialogPanel.ShowConfirmation("Quit Game", "Do you want to quit the game?", QuitGame);
        }

        private void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }

        private void OnSaveSlotsChanged()
        {
            UpdateContinueButton();
        }

        private void UpdateContinueButton()
        {
            _mainMenuView.SetContinueInteractable(_saveSlotService.TryGetMostRecentSaveSlot(out _));
        }
    }
}
