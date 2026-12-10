using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Shared;
using System;
using System.Linq;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Configs
{
    [CreateAssetMenu(menuName = "Configs/ItemsConfig")]
    public sealed class ItemsConfig : ScriptableObject
    {
        [SerializeField]
        private SpecialItemDefinition[] _specialItems;

        public ItemDefinition GetSpecialItemDefinition(SpecialItemId specialItemId)
        {
            var itemDefinition = _specialItems.FirstOrDefault(s => s.SpecialItemId == specialItemId).ItemDefinition;
            if (itemDefinition == null)
            {
                SLog.Error($"Special item with id {specialItemId} is not registered.");
                return null;
            }
            return itemDefinition;
        }
    }

    [Serializable]
    public struct SpecialItemDefinition
    {
        public SpecialItemId SpecialItemId;
        public ItemDefinition ItemDefinition;
    }

    public enum SpecialItemId
    {
        Gold = 10,
        Pneuma = 20,
        Psycha = 30,
    }
}
