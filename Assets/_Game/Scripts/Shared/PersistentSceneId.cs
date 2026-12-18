using Assets._Game.Scripts.Shared.Attributes;
using UnityEngine;

namespace Assets._Game.Scripts.Shared
{
    [DisallowMultipleComponent]
    public sealed class PersistentSceneId : MonoBehaviour
    {
        public const string IdPropertyName = nameof(_id);

        [SerializeField]
        [ReadOnly]
        private string _id;

        /// <summary>
        /// Identifies the game object within its scene; derived from the GlobalObjectId of this component.
        /// </summary>
        public string Id => _id;
    }
}
