using Assets._Game.Scripts.Locations.Markers;
using Assets._Game.Scripts.Shared;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Scripts.Locations
{
    /// <summary>A location loaded into one of the world slots. Its local positions are relative to <see cref="Origin"/>.</summary>
    public sealed class LocationInstance
    {
        private readonly IReadOnlyList<LocationEntranceMarker> _entrances;

        public LocationDefinition Definition { get; }
        public int Slot { get; }
        public Vector2 Origin { get; }
        public Collider2D CameraBorder { get; }

        public LocationInstance(
            LocationDefinition definition,
            int slot,
            Vector2 origin,
            IReadOnlyList<LocationEntranceMarker> entrances,
            Collider2D cameraBorder)
        {
            Definition = definition;
            Slot = slot;
            Origin = origin;
            _entrances = entrances;
            CameraBorder = cameraBorder;
        }

        public Vector2 ToWorld(Vector2 localPosition)
        {
            return localPosition + Origin;
        }

        public Vector2 ToLocal(Vector2 worldPosition)
        {
            return worldPosition - Origin;
        }

        /// <summary>
        /// A local position wins over an entrance id. Without a local position, an entrance id that is missing or unknown
        /// means the first entrance, and a location without entrances gives its origin.
        /// </summary>
        public Vector2 GetWorldPosition(LocationPlacement placement)
        {
            if (placement.LocalPosition.HasValue)
            {
                return ToWorld(placement.LocalPosition.Value);
            }

            if (_entrances.Count == 0)
            {
                SLog.Error($"Location '{Definition.name}' has no entrances; placing at its origin.");
                return Origin;
            }

            if (placement.EntranceId != null)
            {
                for (int i = 0; i < _entrances.Count; i++)
                {
                    var entrance = _entrances[i].LocationEntranceDefinition;
                    if (entrance != null && entrance.Id == placement.EntranceId)
                    {
                        return _entrances[i].Position;
                    }
                }

                SLog.Warn($"Location '{Definition.name}' has no entrance '{placement.EntranceId}'; placing at its first entrance.");
            }

            return _entrances[0].Position;
        }
    }
}
