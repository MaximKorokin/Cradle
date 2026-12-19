using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Configs
{
    [CreateAssetMenu(menuName = "Configs/SaveSlotsConfig")]
    public sealed class SaveSlotsConfig : ScriptableObject
    {
        [field: SerializeField]
        public int SaveSlotCount { get; private set; }
    }
}
