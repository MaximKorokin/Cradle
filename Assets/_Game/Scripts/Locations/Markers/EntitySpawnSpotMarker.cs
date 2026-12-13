using Assets._Game.Scripts.Shared.Attributes;
using UnityEngine;

namespace Assets._Game.Scripts.Locations.Markers
{
    public sealed class EntitySpawnSpotMarker : MonoBehaviour
    {
        public const string IdPropertyName = nameof(_id);

        [SerializeField]
        [ReadOnly]
        private string _id;

        [field: SerializeField]
        public EntitySpawnSpotDefinition Definition { get; private set; }

        /// <summary>
        /// Identifies the marker within its scene; derived from its local file id.
        /// </summary>
        public string Id => _id;
    }
}
