using Assets._Game.Scripts.Shared;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Scripts.Locations
{
    /// <summary>
    /// A location scene loaded into its slot. The scene content is shifted by <see cref="Origin"/>,
    /// so local positions authored in the scene become world positions by adding the origin.
    /// </summary>
    public sealed class LocationInstance
    {
        private readonly IReadOnlyList<LocationEntrancePoint> _entrances;

        public LocationDefinition Definition { get; }
        public int Slot { get; }
        public Vector2 Origin { get; }
        public Collider2D CameraBorder { get; }

        public LocationInstance(
            LocationDefinition definition,
            int slot,
            Vector2 origin,
            IReadOnlyList<LocationEntrancePoint> entrances,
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
                    if (_entrances[i].EntranceId == placement.EntranceId)
                    {
                        return ToWorld(_entrances[i].LocalPosition);
                    }
                }

                SLog.Warn($"Location '{Definition.name}' has no entrance '{placement.EntranceId}'; placing at its first entrance.");
            }

            return ToWorld(_entrances[0].LocalPosition);
        }
    }

    public readonly struct LocationEntrancePoint
    {
        public readonly string EntranceId;
        public readonly Vector2 LocalPosition;

        public LocationEntrancePoint(string entranceId, Vector2 localPosition)
        {
            EntranceId = entranceId;
            LocalPosition = localPosition;
        }
    }
}
