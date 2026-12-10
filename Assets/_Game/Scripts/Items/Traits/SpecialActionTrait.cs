using Assets._Game.Scripts.Entities.Interactions.Action;
using Assets._Game.Scripts.Entities.Modules;
using System;
using UnityEngine;

namespace Assets._Game.Scripts.Items.Traits
{
    [Serializable]
    public sealed class SpecialActionTrait : FunctionalItemTraitBase
    {
        [field: SerializeField]
        public SpecialActionKind Kind { get; private set; }
        [field: SerializeField]
        public ActionDefinition Action { get; private set; }
    }
}
