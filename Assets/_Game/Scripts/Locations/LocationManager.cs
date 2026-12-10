using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Shared;
using Assets._Game.Scripts.Shared.Extensions;
using System;
using System.Threading.Tasks;
using UnityEngine.SceneManagement;

namespace Assets._Game.Scripts.Locations
{
    // TODO: This is a temporary solution until we implement a proper location system with multiple locations loaded at once.
    // DELETEME
    public interface ILocationContext
    {
        LocationDefinition CurrentLocation { get; }
        LocationEntranceDefinition CurrentEntrance { get; }
        bool IsTransitionInProgress { get; }
    }

    public interface ILocationService
    {
        Task LoadInitialLocation(string locationId);
        Task LoadInitialLocation(string locationId, string entranceId);
        Task TransitToLocation(string locationId, string entranceId);
    }

    public sealed class LocationManager : ILocationContext, ILocationService
    {
        private readonly LocationCatalog _locationCatalog;
        private readonly LocationEntranceCatalog _locationEntranceCatalog;
        private readonly IGlobalEventBus _globalEventBus;

        private Scene _currentScene;
        private string _currentLocationId;

        public LocationDefinition CurrentLocation { get; private set; }
        public LocationEntranceDefinition CurrentEntrance { get; private set; }
        public bool IsTransitionInProgress { get; private set; }

        public LocationManager(
            LocationCatalog locationCatalog,
            LocationEntranceCatalog locationEntranceCatalog,
            IGlobalEventBus globalEventBus)
        {
            _locationCatalog = locationCatalog;
            _locationEntranceCatalog = locationEntranceCatalog;
            _globalEventBus = globalEventBus;
        }

        public async Task LoadInitialLocation(string locationId)
        {
            await LoadInitialLocation(locationId, entranceId: null);
        }

        public async Task LoadInitialLocation(string locationId, string entranceId)
        {
            if (CurrentLocation != null)
                throw new InvalidOperationException("Initial location is already loaded.");

            await LoadLocationInternal(locationId, entranceId, false);
        }

        public async Task TransitToLocation(string locationId, string entranceId)
        {
            if (IsTransitionInProgress)
                return;

            await LoadLocationInternal(locationId, entranceId, true);
        }

        private async Task LoadLocationInternal(string locationId, string entranceId, bool unloadCurrent)
        {
            IsTransitionInProgress = true;

            try
            {
                var nextLocation = _locationCatalog.Get(locationId);

                _globalEventBus.Publish(new LocationChangingEvent(_currentLocationId, locationId));

                if (unloadCurrent && _currentScene.IsValid() && _currentScene.isLoaded)
                    await SceneManager.UnloadSceneAsync(_currentScene).AsTask();

                _currentLocationId = nextLocation.Id;
                CurrentLocation = nextLocation;
                CurrentEntrance = entranceId != null ? _locationEntranceCatalog.Get(entranceId) : null;

                var loadOperation = SceneManager.LoadSceneAsync(nextLocation.SceneName, LoadSceneMode.Additive);
                await loadOperation.AsTask();

                _currentScene = SceneManager.GetSceneByName(nextLocation.SceneName);
                if (!_currentScene.IsValid() || !_currentScene.isLoaded)
                    throw new InvalidOperationException($"Scene '{nextLocation.SceneName}' was not loaded.");

                _globalEventBus.Publish(new LocationChangedEvent(locationId, entranceId));
            }
            catch (Exception ex)
            {
                SLog.Error($"Failed to load location '{locationId}': {ex}");
            }
            finally
            {
                IsTransitionInProgress = false;
            }
        }
    }

    public readonly struct LocationChangingEvent : IGlobalEvent
    {
        public readonly string FromLocationId;
        public readonly string ToLocationId;

        public LocationChangingEvent(string fromLocationId, string toLocationId)
        {
            FromLocationId = fromLocationId;
            ToLocationId = toLocationId;
        }
    }

    public readonly struct LocationChangedEvent : IGlobalEvent
    {
        public readonly string LocationId;
        public readonly string EntranceId;

        public LocationChangedEvent(string locationId, string entranceId)
        {
            LocationId = locationId;
            EntranceId = entranceId;
        }
    }
}
