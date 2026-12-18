using Assets._Game.Scripts.Shared;
using UnityEngine;

namespace Assets._Game.Scripts.Locations.Markers
{
    [RequireComponent(typeof(PersistentSceneId))]
    public sealed class EntitySpawnSpotMarker : MonoBehaviour
    {
        [field: SerializeField]
        public EntitySpawnSpotDefinition Definition { get; private set; }

        public string Id => GetComponent<PersistentSceneId>().Id;
    }
}
