using Assets._Game.Scripts.Infrastructure.Persistence;
using UnityEngine.SceneManagement;

namespace Assets._Game.Scripts.Infrastructure.App
{
    public sealed class SceneFlowService
    {
        private const string MainMenuSceneName = "MainMenu";
        private const string GameSceneName = "Game";

        private readonly SaveSlotService _saveSlotService;

        private MainMenuNotice? _pendingMainMenuNotice;

        public SceneFlowService(SaveSlotService saveSlotService)
        {
            _saveSlotService = saveSlotService;
        }

        public void LoadMainMenu()
        {
            SceneManager.LoadScene(MainMenuSceneName, LoadSceneMode.Single);
        }

        /// <summary>Loads the main menu, which shows <paramref name="notice"/> when it opens.</summary>
        public void LoadMainMenu(MainMenuNotice notice)
        {
            _pendingMainMenuNotice = notice;
            LoadMainMenu();
        }

        public void LoadGame(string saveSlotKey)
        {
            _saveSlotService.SelectSaveSlot(saveSlotKey);
            SceneManager.LoadScene(GameSceneName, LoadSceneMode.Single);
        }

        public bool TryTakeMainMenuNotice(out MainMenuNotice notice)
        {
            notice = _pendingMainMenuNotice.GetValueOrDefault();
            var hasNotice = _pendingMainMenuNotice.HasValue;
            _pendingMainMenuNotice = null;
            return hasNotice;
        }
    }

    /// <summary>What the main menu tells the player when it opens.</summary>
    public enum MainMenuNotice
    {
        GameLoadFailed,
    }
}
