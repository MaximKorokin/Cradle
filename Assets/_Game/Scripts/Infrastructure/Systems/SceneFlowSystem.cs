using Assets._Game.Scripts.Infrastructure.App;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Persistence;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class SceneFlowSystem : SystemBase
    {
        private readonly SceneFlowService _sceneFlowService;
        private readonly SaveSlotService _saveSlotService;

        public SceneFlowSystem(
            IGlobalEventBus globalEventBus,
            SceneFlowService sceneFlowService,
            SaveSlotService saveSlotService) : base(globalEventBus)
        {
            _sceneFlowService = sceneFlowService;
            _saveSlotService = saveSlotService;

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
            _sceneFlowService.LoadMainMenu(new MainMenuMessage("Load Failed", $"Save Slot {_saveSlotService.ActiveSaveSlotNumber} could not be loaded."));
        }
    }

    public readonly struct ExitToMainMenuRequest : IGlobalEvent
    {
    }
}
