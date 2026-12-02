using Assets._Game.Scripts.Shared;
using UnityEngine;

namespace Assets._Game.Scripts.Locations
{
    [CreateAssetMenu(fileName = "Location", menuName = "Game/LocationDefinition")]
    public sealed class LocationDefinition : GuidScriptableObject
    {
        [field: SerializeField]
        public string DisplayName { get; private set; }

        [field: SerializeField]
        public string SceneName { get; private set; }

        [field: SerializeField]
        public LocationType Type { get; private set; }

        [field: SerializeField]
        [field: Tooltip("The default transition definition to use when dying in this location.")]
        public LocationTransitionDefinition ReviveLocationTransitionDefinition { get; private set; }
    }

    public enum LocationType
    {
        None = 0,
        Town = 1,
        Wilderness = 2,
        Dungeon = 3,
    }
}
