using Assets._Game.Scripts.Entities.Modules;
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

        /// <summary>
        /// The first location change of the player comes before it becomes the player,
        /// so the spawn of the player sets the border of its location.
        /// </summary>
        private void OnEntitySpawned(EntitySpawnedEvent e)
        {
            if (e.Entity != _playerProvider.Player)
            {
                return;
            }

            _cameraService.Follow(e.Entity);
            if (_locationRegistry.TryGetLoaded(e.Entity.GetModule<LocationModule>().CurrentLocationId, out var location))
            {
                _cameraService.SetConfiner(location.CameraBorder);
            }
            _cameraService.SnapToTarget();
        }

        private void OnEntityLocationChanged(EntityLocationChangedEvent e)
        {
            if (e.Entity != _playerProvider.Player || !_locationRegistry.TryGetLoaded(e.ToLocationId, out var location))
            {
                return;
            }

            _cameraService.SetConfiner(location.CameraBorder);
            _cameraService.SnapToTarget();
        }
    }
}
