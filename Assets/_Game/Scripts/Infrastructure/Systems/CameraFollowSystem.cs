using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Locations;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class CameraFollowSystem : SystemBase
    {
        private readonly ICameraService _cameraService;
        private readonly IPlayerProvider _playerProvider;
        private readonly ILocationRegistry _locationRegistry;

        public CameraFollowSystem(
            IGlobalEventBus globalEventBus,
            ICameraService cameraService,
            IPlayerProvider playerProvider,
            ILocationRegistry locationRegistry) : base(globalEventBus)
        {
            _cameraService = cameraService;
            _playerProvider = playerProvider;
            _locationRegistry = locationRegistry;

            TrackGlobalEvent<EntitySpawnedEvent>(OnEntitySpawned);
            TrackGlobalEvent<EntityLocationChangedEvent>(OnEntityLocationChanged);
        }

        public void OnEntitySpawned(EntitySpawnedEvent e)
        {
            if (e.Entity != _playerProvider.Player)
            {
                return;
            }

            _cameraService.Follow(e.Entity);
            _cameraService.SnapToTarget();
        }

        private void OnEntityLocationChanged(EntityLocationChangedEvent e)
        {
            if (e.Entity != _playerProvider.Player || !_locationRegistry.TryGetLoaded(e.ToLocationId, out var location))
            {
                return;
            }

            _cameraService.SetConfiner(location.CameraBorder);
            // Locations lie far apart in one world, so the camera jumps instead of flying to the new location
            _cameraService.SnapToTarget();
        }
    }
}
