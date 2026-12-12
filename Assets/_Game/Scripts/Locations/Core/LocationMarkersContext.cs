using Assets._Game.Scripts.Locations.Markers;
using Assets._Game.Scripts.Shared;
using System.Collections.Generic;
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

        public LocationEntrancePoint[] GetEntrancePoints(Vector2 origin)
        {
            LoadMarkers();
            var entrancePoints = new LocationEntrancePoint[LocationEntranceMarkers.Length];
            for (int i = 0; i < LocationEntranceMarkers.Length; i++)
            {
                var marker = LocationEntranceMarkers[i];
                var entranceId = marker.LocationEntranceDefinition != null ? marker.LocationEntranceDefinition.Id : null;
                entrancePoints[i] = new LocationEntrancePoint(entranceId, (Vector2)marker.Position - origin);
            }
            return entrancePoints;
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

        private void OnValidate()
        {
            var ids = new HashSet<string>();
            foreach (var marker in GetComponentsInChildren<EntitySpawnSpotMarker>(true))
            {
                if (!string.IsNullOrWhiteSpace(marker.Id) && !ids.Add(marker.Id))
                {
                    // A duplicated marker GameObject copies the id of its original
                    SLog.Error($"Spawn spot marker '{marker.name}' in '{name}' shares id '{marker.Id}' with another marker. Run 'Regenerate Id' on the copy.");
                }
            }
        }
    }
}
