using Assets._Game.Scripts.Infrastructure.App;
using Assets._Game.Scripts.Infrastructure.Game;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class SceneFlowSystem : SystemBase
    {
        private readonly SceneFlowService _sceneFlowService;

        public SceneFlowSystem(
            IGlobalEventBus globalEventBus,
            SceneFlowService sceneFlowService) : base(globalEventBus)
        {
            _sceneFlowService = sceneFlowService;

            TrackGlobalEvent<ExitToMainMenuRequest>(OnExitToMainMenuRequested);
            TrackGlobalEvent<GameLoadFailedEvent>(OnGameLoadFailed);
        }

        private void OnExitToMainMenuRequested(ExitToMainMenuRequest r)
        {
            GlobalEventBus.Publish(new SaveGameRequest());
            _sceneFlowService.LoadMainMenu();
        }

        private void OnGameLoadFailed(GameLoadFailedEvent e)
        {
            _sceneFlowService.LoadMainMenu(MainMenuEntryNotice.GameLoadFailed);
        }
    }

    public readonly struct ExitToMainMenuRequest : IGlobalEvent
    {
    }
}
