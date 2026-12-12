using UnityEngine;

namespace Assets._Game.Scripts.Locations
{
    /// <summary>
    /// Where to put an entity: a location and, inside it, a position relative to the location origin or an entrance.
    /// Without both the entity goes to the first entrance.
    /// </summary>
    public readonly struct LocationPlacement
    {
        public readonly LocationDefinition Location;
        public readonly string EntranceId;
        public readonly Vector2? LocalPosition;

        public LocationPlacement(LocationDefinition location, string entranceId = null, Vector2? localPosition = null)
        {
            Location = location;
            EntranceId = entranceId;
            LocalPosition = localPosition;
        }

        public static LocationPlacement FromTransition(LocationTransitionData transitionData)
        {
            var entrance = transitionData.EntranceDefinition;
            return new LocationPlacement(transitionData.LocationDefinition, entrance != null ? entrance.Id : null);
        }
    }
}
