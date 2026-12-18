using Assets._Game.Scripts.Infrastructure.App;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.UI.Core;
using UnityEngine.SceneManagement;
using VContainer.Unity;

namespace Assets._Game.Scripts.Infrastructure.Game
{
    public class GameBootstrap : IStartable
    {
        private const string UIRootSceneName = "UIRoot";

        private readonly IGlobalEventBus _globalEventBus;
        private readonly SceneFlowService _sceneFlowService;

        public GameBootstrap(
            IGlobalEventBus globalEventBus,
            SceneFlowService sceneFlowService)
        {
            _globalEventBus = globalEventBus;
            _sceneFlowService = sceneFlowService;

            _globalEventBus.SubscribeOnce<UIInitializedEvent>(OnUIInitialized);
            _globalEventBus.SubscribeOnce<ExitToMainMenuRequest>(OnExitToMainMenuRequested);
        }

        public void Start()
        {
            SceneManager.LoadScene(UIRootSceneName, LoadSceneMode.Additive);
        }

        private void OnUIInitialized(UIInitializedEvent e)
        {
            _globalEventBus.Publish(new GameInitializedEvent());
            _globalEventBus.Publish(new LoadGameRequest());
        }

        private void OnExitToMainMenuRequested(ExitToMainMenuRequest r)
        {
            _globalEventBus.Publish(new SaveGameRequest());
            _sceneFlowService.LoadMainMenu();
        }
    }

    public readonly struct GameInitializedEvent : IGlobalEvent
    {
    }

    public readonly struct ExitToMainMenuRequest : IGlobalEvent
    {
    }
}
