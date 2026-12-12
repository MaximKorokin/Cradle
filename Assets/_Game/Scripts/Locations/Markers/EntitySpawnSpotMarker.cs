using Assets._Game.Scripts.Shared.Attributes;
using Assets._Game.Scripts.Shared.Utils;
#if UNITY_EDITOR
using UnityEditor;
#endif
using UnityEngine;

namespace Assets._Game.Scripts.Locations.Markers
{
    public sealed class EntitySpawnSpotMarker : MonoBehaviour
    {
        [SerializeField]
        [ReadOnly]
        private string _id;

        [field: SerializeField]
        public EntitySpawnSpotDefinition Definition { get; private set; }

        public string Id => _id;

        private void OnValidate()
        {
            if (string.IsNullOrWhiteSpace(_id))
            {
                RegenerateId();
            }
        }

        [ContextMenu("Regenerate Id")]
        private void RegenerateId()
        {
            _id = IdUtils.GenerateId();
#if UNITY_EDITOR
            EditorUtility.SetDirty(this);
#endif
        }
    }
}
