using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Entities.Interactions.Action;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Entities.Units;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Crafting;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Loot;
using Assets._Game.Scripts.Items.Shop;
using Assets._Game.Scripts.Quests;
using Assets._Game.Scripts.Shared;
using System;
using System.Linq;
using UnityEngine;

namespace Assets._Game.Scripts.Entities
{
    [CreateAssetMenu(menuName = "Definitions/Entity")]
    public class EntityDefinition : GuidScriptableObject
    {
        [field: SerializeField]
        public EntityVisualModel VisualModel { get; private set; }
        [field: SerializeField]
        public string DisplayName { get; private set; }

        [SerializeReference]
        [SerializeField]
        private EntityModuleDefinition[] _modules = Array.Empty<EntityModuleDefinition>();

        public EntityModuleDefinition[] Modules => _modules;

        public bool TryGetModuleDefinition<T>(out T module) where T : EntityModuleDefinition
        {
            module = _modules.FirstOrDefault(m => m is T) as T;
            return module != null;
        }
    }

    [Serializable]
    public abstract class EntityModuleDefinition
    {
        public bool Enabled = true;
    }

    [Serializable]
    public class PersistenceModuleDefinition : EntityModuleDefinition
    {
        /// <summary>
        /// Key of the only instance of the entity, such as the player. Left empty for entities
        /// with several instances: their spawner gives each instance its own key.
        /// </summary>
        public string PersistenceKey;
    }

    [Serializable]
    public class InventoryModuleDefinition : EntityModuleDefinition
    {
        public int SlotsAmount;
    }

    [Serializable]
    public class EquipmentModuleDefinition : EntityModuleDefinition
    {
        public EquipmentSlotType[] EquipmentSlots;
        public ItemUseSettings ManualItemUseSettings;
        public ItemDefinition[] DefaultItems;
    }

    [Serializable]
    public class StatsModuleDefinition : EntityModuleDefinition
    {
        public StatsDefinition Stats;
    }

    [Serializable]
    public class StatusEffectModuleDefinition : EntityModuleDefinition
    {

    }

    [Serializable]
    public class ControlModuleDefinition : EntityModuleDefinition
    {
        [SerializeReference]
        public ControlProviderData ControlProvider;
    }

    [Serializable]
    public class ActionModuleDefinition : EntityModuleDefinition
    {
        public SpecialActionDefinition[] SpecialActions;
        public ActionDefinition[] Actions;
    }

    [Serializable]
    public struct SpecialActionDefinition
    {
        public SpecialActionKind Kind;
        public ActionDefinition Action;
    }

    [Serializable]
    public class FactionModuleDefinition : EntityModuleDefinition
    {
        public Faction.Faction Faction;
    }

    [Serializable]
    public class KillRewardModuleDefinition : EntityModuleDefinition
    {
        public int Experience;
        public LootTable LootTable;
    }

    [Serializable]
    public class DespawnModuleDefinition : EntityModuleDefinition
    {
        public float DespawnDelay;
        public DespawnCounterStartTrigger Trigger;
    }

    public enum DespawnCounterStartTrigger
    {
        OnSpawn, OnDeath
    }

    [Serializable]
    public class WanderBehaviourModuleDefinition : EntityModuleDefinition
    {
        public float MinIdleTime;
        public float MaxIdleTime;
        public float WanderRadius;
    }

    [Serializable]
    public class LevelingModuleDefinition : EntityModuleDefinition
    {
        public int Level;
    }

    [Serializable]
    public sealed class QuestModuleDefinition : EntityModuleDefinition
    {
    }

    [Serializable]
    public class PromptModuleDefinitionBase : EntityModuleDefinition
    {
        public string PromptText = "Interact";
        public float Radius = 1;
    }

    [Serializable]
    public class StorageModuleDefinition : PromptModuleDefinitionBase
    {
        public int SlotsAmount;
    }

    [Serializable]
    public sealed class ShopModuleDefinition : PromptModuleDefinitionBase
    {
        [field: SerializeField]
        public ShopDefinition ShopDefinition { get; private set; }
    }

    [Serializable]
    public sealed class QuestGiverModuleDefinition : PromptModuleDefinitionBase
    {
        [field: SerializeField]
        public QuestDefinition[] OfferedQuests { get; private set; }
    }

    [Serializable]
    public sealed class CraftingModuleDefinition : PromptModuleDefinitionBase
    {
        [field: SerializeField]
        public string CrafterName { get; private set; }
        [field: SerializeField]
        public CraftingRecipeDefinition[] Recipes { get; private set; }
    }

    [Serializable]
    public sealed class CreatureModuleDefinition : EntityModuleDefinition
    {
    }
}
