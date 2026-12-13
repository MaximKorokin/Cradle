using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.UI.Views.Widgets;
using VContainer;

namespace Assets._Game.Scripts.UI.Systems
{
    public sealed class LocationAnnounceUISystem : UISystemBase
    {
        private LocationCatalog _locationCatalog;
        private IPlayerProvider _playerProvider;
        private LocationAnnounceWidget _locationAnnounceView;

        [Inject]
        private void Construct(
            IGlobalEventBus globalEventBus,
            LocationCatalog locationCatalog,
            IPlayerProvider playerProvider,
            LocationAnnounceWidget locationAnnounceView)
        {
            BaseConstruct(globalEventBus);

            _locationCatalog = locationCatalog;
            _playerProvider = playerProvider;
            _locationAnnounceView = locationAnnounceView;

            TrackGlobalEvent<EntitySpawnedEvent>(OnEntitySpawned);
            TrackGlobalEvent<EntityLocationChangedEvent>(OnEntityLocationChanged);
        }

        /// <summary>
        /// The first location change of the player comes before it becomes the player,
        /// so the spawn of the player announces the location it spawned in.
        /// </summary>
        private void OnEntitySpawned(EntitySpawnedEvent e)
        {
            if (e.Entity == _playerProvider.Player)
            {
                Announce(e.Entity.GetModule<LocationModule>().CurrentLocationId);
            }
        }

        private void OnEntityLocationChanged(EntityLocationChangedEvent e)
        {
            if (e.Entity == _playerProvider.Player)
            {
                Announce(e.ToLocationId);
            }
        }

        private void Announce(string locationId)
        {
            if (_locationCatalog.TryGet(locationId, out var locationDefinition))
            {
                _locationAnnounceView.Show(locationDefinition.DisplayName);
            }
        }
    }
}
