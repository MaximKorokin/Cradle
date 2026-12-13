using Assets._Game.Scripts.Shared.Attributes;
using Assets._Game.Scripts.Shared.Utils;
using UnityEngine;

namespace Assets._Game.Scripts.Shared
{
    public abstract class GuidScriptableObject : ScriptableObject
    {
        public const string IdPropertyName = nameof(_id);

        [SerializeField]
        [ReadOnly]
        private string _id;

        /// <summary>
        /// The GUID of the asset file, or a generated id for an instance that is not saved as an asset.
        /// </summary>
        public string Id => _id;

        protected virtual void OnValidate()
        {
        }

        protected virtual void OnEnable()
        {
            if (string.IsNullOrWhiteSpace(_id))
            {
                _id = IdUtils.GenerateId();
            }
        }
    }
}
