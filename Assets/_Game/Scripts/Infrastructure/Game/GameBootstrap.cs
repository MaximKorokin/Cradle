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

        public GameBootstrap(IGlobalEventBus globalEventBus)
        {
            _globalEventBus = globalEventBus;

            _globalEventBus.SubscribeOnce<UIInitializedEvent>(OnUIInitialized);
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
    }

    public readonly struct GameInitializedEvent : IGlobalEvent
    {
    }
}
