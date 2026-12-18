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
        }

        private void OnExitToMainMenuRequested(ExitToMainMenuRequest r)
        {
            GlobalEventBus.Publish(new SaveGameRequest());
            _sceneFlowService.LoadMainMenu();
        }
    }

    public readonly struct ExitToMainMenuRequest : IGlobalEvent
    {
    }
}
