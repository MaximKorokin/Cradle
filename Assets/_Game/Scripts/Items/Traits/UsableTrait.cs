using Assets._Game.Scripts.Entities.Modules;
using System;
using UnityEngine;

namespace Assets._Game.Scripts.Items.Traits
{
    [Serializable]
    public sealed class UsableTrait : ItemTraitBase
    {
        [field: SerializeField]
        public bool Consumable { get; private set; }
        [field: SerializeField]
        public float Cooldown { get; private set; }
        [field: SerializeField]
        public RestrictionState RequiredRestrictionState { get; private set; }
        [field: SerializeField]
        public RestrictionState LimitingRestrictionState { get; private set; } = RestrictionState.Disabled | RestrictionState.Dead;
    }
}
