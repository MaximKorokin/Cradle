using Assets._Game.Scripts.Infrastructure.Persistence;
using UnityEngine.SceneManagement;

namespace Assets._Game.Scripts.Infrastructure.App
{
    public sealed class SceneFlowService
    {
        private const string MainMenuSceneName = "MainMenu";
        private const string GameSceneName = "Game";

        private readonly SaveSlotService _saveSlotService;

        private MainMenuMessage? _pendingMainMenuMessage;

        public SceneFlowService(SaveSlotService saveSlotService)
        {
            _saveSlotService = saveSlotService;
        }

        public void LoadMainMenu()
        {
            SceneManager.LoadScene(MainMenuSceneName, LoadSceneMode.Single);
        }

        /// <summary>Loads the main menu, which shows <paramref name="message"/> when it opens.</summary>
        public void LoadMainMenu(MainMenuMessage message)
        {
            _pendingMainMenuMessage = message;
            LoadMainMenu();
        }

        public void LoadGame(string saveSlotKey)
        {
            _saveSlotService.SelectSaveSlot(saveSlotKey);
            SceneManager.LoadScene(GameSceneName, LoadSceneMode.Single);
        }

        public bool TryTakeMainMenuMessage(out MainMenuMessage message)
        {
            message = _pendingMainMenuMessage.GetValueOrDefault();
            var hasMessage = _pendingMainMenuMessage.HasValue;
            _pendingMainMenuMessage = null;
            return hasMessage;
        }
    }

    public readonly struct MainMenuMessage
    {
        public readonly string Title;
        public readonly string Text;

        public MainMenuMessage(string title, string text)
        {
            Title = title;
            Text = text;
        }
    }
}
