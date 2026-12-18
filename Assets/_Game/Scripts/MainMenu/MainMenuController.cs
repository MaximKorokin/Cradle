using Assets._Game.Scripts.Infrastructure.App;
using Assets._Game.Scripts.Infrastructure.Persistence;
using System;
using VContainer.Unity;

namespace Assets._Game.Scripts.MainMenu
{
    public sealed class MainMenuController : IStartable, IDisposable
    {
        private readonly MainMenuView _mainMenuView;
        private readonly ConfirmationPanel _confirmationPanel;
        private readonly SaveSlotService _saveSlotService;
        private readonly SceneFlowService _sceneFlowService;

        public MainMenuController(
            MainMenuView mainMenuView,
            ConfirmationPanel confirmationPanel,
            SaveSlotService saveSlotService,
            SceneFlowService sceneFlowService)
        {
            _mainMenuView = mainMenuView;
            _confirmationPanel = confirmationPanel;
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

        private void OnQuitButtonClicked()
        {
            _confirmationPanel.Show("Quit Game", "Do you want to quit the game?", QuitGame);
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
