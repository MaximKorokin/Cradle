using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class PlayerControlSystem : SystemBase
    {
        private readonly ICameraService _cameraService;
        private readonly PlayerControlProvider _playerControlProvider;
        private readonly PlayerContext _playerContext;
        private readonly MoveTargetIndicatorView _moveTargetIndicatorView;

        private bool _isMoving;

        public PlayerControlSystem(
            ICameraService cameraService,
            PlayerControlProvider playerControlProvider,
            PlayerContext playerContext,
            MoveTargetIndicatorConfig moveTargetIndicatorConfig,
            IGlobalEventBus globalEventBus) : base(globalEventBus)
        {
            _cameraService = cameraService;
            _playerControlProvider = playerControlProvider;
            _playerContext = playerContext;

            _moveTargetIndicatorView = Object.Instantiate(moveTargetIndicatorConfig.Prefab);
            _moveTargetIndicatorView.gameObject.SetActive(false);

            TrackGlobalEvent<PlayerAssignRequest>(OnPlayerAssignRequested);
            TrackGlobalEvent<PointerDownEvent>(OnPointerDown);
            TrackGlobalEvent<PointerUpEvent>(OnPointerUp);
            TrackGlobalEvent<PointerMoveEvent>(OnPointerMove);
        }

        private void OnPlayerAssignRequested(PlayerAssignRequest request)
        {
            _playerContext.Player?.Publish(new ControlProviderRemoveRequest(_playerControlProvider));

            _playerContext.SetPlayer(request.Player);

            request.Player.Publish(new ControlProviderAddRequest(_playerControlProvider));
            request.Player.Publish(new EntityAiToggleRequest(false));
        }

        private void OnPointerDown(PointerDownEvent e)
        {
            if (e.Context.IsOverUI)
            {
                return;
            }

            var cameraViewport = _cameraService.Camera.ScreenToViewportPoint(e.Context.ScreenPosition);
            if (cameraViewport.x < 0 || cameraViewport.x > 1 || cameraViewport.y < 0 || cameraViewport.y > 1)
            {
                return;
            }

            _isMoving = true;
            var worldPosition = (Vector2)_cameraService.Camera.ScreenToWorldPoint(e.Context.ScreenPosition);
            _playerControlProvider.SetMoveTarget(worldPosition);
            _moveTargetIndicatorView.PlayAt(worldPosition);
        }

        private void OnPointerUp(PointerUpEvent e)
        {
            _isMoving = false;
        }

        private void OnPointerMove(PointerMoveEvent e)
        {
            if (e.Context.IsOverUI || !e.Context.IsPressed || !_isMoving)
            {
                return;
            }

            var worldPosition = (Vector2)_cameraService.Camera.ScreenToWorldPoint(e.Context.ScreenPosition);
            _playerControlProvider.SetMoveTarget(worldPosition);
        }
    }

    public readonly struct PlayerAssignRequest : IGlobalEvent
    {
        public readonly Entity Player;

        public PlayerAssignRequest(Entity player)
        {
            Player = player;
        }
    }

    /// <summary>Makes the spawned entity the player before its spawn completes.</summary>
    public sealed class PlayerEntityPostInitializer : IEntityPostInitializer
    {
        private readonly IGlobalEventBus _globalEventBus;

        public PlayerEntityPostInitializer(IGlobalEventBus globalEventBus)
        {
            _globalEventBus = globalEventBus;
        }

        public void PostInitialize(Entity entity)
        {
            _globalEventBus.Publish(new PlayerAssignRequest(entity));
        }
    }
}
