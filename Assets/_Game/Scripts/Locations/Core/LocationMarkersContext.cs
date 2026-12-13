using Assets._Game.Scripts.Locations.Markers;
using System.Linq;
using UnityEngine;

namespace Assets._Game.Scripts.Locations.Core
{
    public sealed class LocationMarkersContext : MonoBehaviour
    {
        [SerializeField]
        private bool _autoLoadChildrenMarkers = true;

        private EntitySpawnSpotRuntime[] _entitySpawnSpotRuntimes;

        [field: SerializeField]
        public LocationEntranceMarker[] LocationEntranceMarkers { get; private set; }
        [field: SerializeField]
        public LocationTransitionMarker[] LocationTransitionMarkers { get; private set; }
        [field: SerializeField]
        public EntitySpawnSpotMarker[] EntitySpawnSpotMarkers { get; private set; }

        public EntitySpawnSpotRuntime[] GetEntitySpawnSpotRuntimes(Vector2 origin)
        {
            LoadMarkers();
            if (_entitySpawnSpotRuntimes != null)
            {
                return _entitySpawnSpotRuntimes;
            }

            _entitySpawnSpotRuntimes = new EntitySpawnSpotRuntime[EntitySpawnSpotMarkers.Length];
            for (int i = 0; i < EntitySpawnSpotMarkers.Length; i++)
            {
                var marker = EntitySpawnSpotMarkers[i];
                var localCenter = (Vector2)marker.transform.position - origin;
                _entitySpawnSpotRuntimes[i] = marker.Definition.CreateRuntime(marker.Id, localCenter);
            }
            return _entitySpawnSpotRuntimes;
        }

        public LocationEntranceMarker[] GetEntranceMarkers()
        {
            LoadMarkers();
            return LocationEntranceMarkers;
        }

        private void LoadMarkers()
        {
            if (_autoLoadChildrenMarkers)
            {
                LocationEntranceMarkers = LocationEntranceMarkers.Union(GetComponentsInChildren<LocationEntranceMarker>(false)).ToArray();
                LocationTransitionMarkers = LocationTransitionMarkers.Union(GetComponentsInChildren<LocationTransitionMarker>(false)).ToArray();
                EntitySpawnSpotMarkers = EntitySpawnSpotMarkers.Union(GetComponentsInChildren<EntitySpawnSpotMarker>(false)).ToArray();
            }
        }
    }
}
