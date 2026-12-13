using Assets._Game.Scripts.Infrastructure.Game;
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

            TrackGlobalEvent<EntityLocationChangedEvent>(OnEntityLocationChanged);
        }

        private void OnEntityLocationChanged(EntityLocationChangedEvent e)
        {
            if (e.Entity != _playerProvider.Player || !_locationCatalog.TryGet(e.ToLocationId, out var locationDefinition))
            {
                return;
            }

            _locationAnnounceView.Show(locationDefinition.DisplayName);
        }
    }
}
