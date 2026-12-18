using Assets._Game.Scripts.Infrastructure.Persistence;
using UnityEngine.SceneManagement;

namespace Assets._Game.Scripts.Infrastructure.App
{
    public sealed class SceneFlowService
    {
        private const string MainMenuSceneName = "MainMenu";
        private const string GameSceneName = "Game";

        private readonly SaveSlotService _saveSlotService;

        public SceneFlowService(SaveSlotService saveSlotService)
        {
            _saveSlotService = saveSlotService;
        }

        public void LoadMainMenu()
        {
            SceneManager.LoadScene(MainMenuSceneName, LoadSceneMode.Single);
        }

        public void LoadGame(string saveSlotKey)
        {
            _saveSlotService.SelectSaveSlot(saveSlotKey);
            SceneManager.LoadScene(GameSceneName, LoadSceneMode.Single);
        }
    }
}
