using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Interactions.Steps;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Entities.StatusEffects;
using Assets._Game.Scripts.Infrastructure.Calculators;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.ItemSets;
using Assets._Game.Scripts.Items.Traits;
using Assets._Game.Scripts.Shared.Extensions;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class StatSystem : EntitySystemBase, ITickSystem
    {
        private readonly StatTickController _tickController;
        private readonly DerivedStatsCalculator _derivedStatsCalculator;
        private readonly LevelingConfig _levelingConfig;
        private readonly ItemSetDefinitionCatalog _itemSetCatalog;

        // Includes dead entities, so modifiers from equipment and status effects that change while dead are applied
        private static readonly EntityQuery StatSourcesQuery =
            new EntityQuery(
                RestrictionState.Disabled,
                new[] { typeof(StatModule), typeof(HealthModule), typeof(RestrictionStateModule), }
            );

        protected override EntityQuery EntityQuery { get; } =
            new EntityQuery(
                RestrictionState.Disabled | RestrictionState.Dead,
                new[] { typeof(StatModule), typeof(HealthModule), typeof(RestrictionStateModule), }
            );

        public StatSystem(
            IGlobalEventBus globalEventBus,
            EntityRepository repository,
            DerivedStatsCalculator derivedStatsCalculator,
            StatsConfig statsConfig,
            LevelingConfig levelingConfig,
            ItemSetDefinitionCatalog itemSetCatalog) : base(globalEventBus, repository)
        {
            _tickController = new(statsConfig);
            _derivedStatsCalculator = derivedStatsCalculator;
            _levelingConfig = levelingConfig;
            _itemSetCatalog = itemSetCatalog;

            TrackEntityEvent<EquipmentChangedEvent>(OnEquipmentChanged, StatSourcesQuery);
            TrackEntityEvent<InventoryChangedEvent>(OnInventoryChanged, StatSourcesQuery);
            TrackEntityEvent<StatusEffectChangedEvent>(OnStatusEffectChanged, StatSourcesQuery);
            TrackEntityEvent<StatChangedEvent>(OnStatChanged, StatSourcesQuery);
            TrackEntityEvent<LevelChangedEvent>(OnLevelChanged, StatSourcesQuery);
            TrackEntityCreatedEvent(OnEntityCreated);

            TrackGlobalEvent<DamageAppliedEvent>(OnDamageApplied);
        }

        public void Tick(float delta)
        {
            if (!_tickController.TryStartTick())
            {
                return;
            }

            IterateMatchingEntities(_tickController.Tick);
        }

        private void OnEntityCreated(Entity entity)
        {
            if (!EntityQuery.Match(entity))
            {
                return;
            }

            _derivedStatsCalculator.RecalculateDerivedStats(entity);

            // Apply stat modifiers from currently equipped items (if any)
            if (entity.TryGetModule<EquipmentModule>(out var equipmentModule))
            {
                foreach (var (slot, item) in equipmentModule.Equipment.Enumerate())
                {
                    if (item == null)
                    {
                        continue;
                    }

                    var equipmentChangedEvent = new EquipmentChangedEvent(slot, item.Value, EquipmentChangeKind.Equipped);
                    OnEquipmentChanged(entity, equipmentChangedEvent);
                }
            }

            // Apply weight and stat modifiers from items in inventory (if any)
            if (entity.TryGetModule<InventoryModule>(out var inventoryModule))
            {
                foreach (var (slot, item) in inventoryModule.Inventory.Enumerate())
                {
                    if (item == null)
                    {
                        continue;
                    }

                    var inventoryChangedEvent = new InventoryChangedEvent(inventoryModule.Inventory, slot, item.Value, InventoryChangeKind.Added);
                    OnInventoryChanged(entity, inventoryChangedEvent);
                }
            }

            // Apply stat modifiers from active status effects (if any)
            if (entity.TryGetModule<StatusEffectModule>(out var statusEffectModule))
            {
                foreach (var statusEffect in statusEffectModule.StatusEffects.GetStatusEffects())
                {
                    var statusEffectChangedEvent = new StatusEffectChangedEvent(new() { Kind = StatusEffectChangeKind.Added, StatusEffect = statusEffect });
                    OnStatusEffectChanged(entity, statusEffectChangedEvent);
                }
            }

            // Apply stat modifiers from current level
            if (entity.TryGetModule<LevelingModule>(out var levelingModule))
            {
                OnLevelChanged(entity, new LevelChangedEvent(levelingModule.Level, levelingModule.Level));
            }
        }

        private void OnEquipmentChanged(Entity entity, EquipmentChangedEvent e)
        {
            var statModule = entity.GetModule<StatModule>();

            using (statModule.Stats.BeginTransaction())
            {
                var source = StatModifierSource.FromEquipmentSlot(e.Slot);

                // Always remove previous modifiers from this slot (covers unequip/replace/update)
                statModule.RemoveModifiers(source);

                // Apply new modifiers if something is equipped now and change weight
                if (e.Kind != EquipmentChangeKind.Unequipped && e.Item != null)
                {
                    AddWeightModifierFromItem(e.Item.Value, statModule, source);

                    var modifiers = ExtractStatModifiers(entity, e.Item.Value, ItemTrigger.WhileEquipped);
                    if (modifiers.Count > 0)
                    {
                        statModule.AddModifiers(source, modifiers);
                    }
                }

                // Recalculate item set bonuses
                if (e.Kind == EquipmentChangeKind.Equipped || e.Kind == EquipmentChangeKind.Unequipped)
                {
                    RecalculateItemSetBonuses(entity, statModule);
                }
            }
        }

        private static List<StatModifier> ExtractStatModifiers(Entity entity, ItemStackSnapshot item, ItemTrigger trigger)
        {
            var result = new List<StatModifier>();
            var triggerContext = new ItemTriggerContext(entity, trigger, item);

            // Extract stat modifiers from StatModifiersTrait
            foreach (var trait in item.GetFunctionalTraits<StatModifiersTrait>(trigger))
            {
                if (trait.CanTrigger(triggerContext))
                {
                    result.AddRange(trait.Modifiers);
                }
            }

            // Extract stat modifiers from EnchantableTrait
            if (item.InstanceData != null && item.InstanceData.TryGet<EnchantInstanceData>(out var enchantInstanceData))
            {
                foreach (var trait in item.GetFunctionalTraits<EnchantableTrait>(trigger))
                {
                    if (trait.CanTrigger(triggerContext))
                    {
                        result.AddRange(trait.ItemEnchantingDefinition.Levels
                            .Take(enchantInstanceData.Level)
                            .SelectMany(level => level.Bonuses));
                    }
                }
            }

            return result;
        }

        private static void AddWeightModifierFromItem(ItemStackSnapshot item, StatModule stats, StatModifierSource source)
        {
            stats.AddModifiers(source, new StatModifier(StatId.CarryWeight, StatStage.Add, StatOperation.Add, item.Definition.Weight * item.Amount).Yield());
        }

        private void RecalculateItemSetBonuses(Entity entity, StatModule statModule)
        {
            statModule.RemoveModifiers(StatModifierSource.ItemSet);

            if (!entity.TryGetModule<EquipmentModule>(out var equipmentModule))
            {
                return;
            }

            var equippedItems = equipmentModule.Equipment
                .Enumerate()
                .Where(x => x.Snapshot != null)
                .Select(item => item.Snapshot.Value)
                .ToArray();

            var equippedSets = equippedItems
                .Select(item => _itemSetCatalog.GetSetByItem(item.Definition))
                .Where(set => set != null)
                .Distinct()
                .ToArray();

            foreach (var itemSet in equippedSets)
            {
                var bonuses = itemSet.GetItemsBonuses(equippedItems);
                foreach (var bonus in bonuses)
                {
                    if (bonus.Modifiers.Count > 0)
                    {
                        statModule.AddModifiers(StatModifierSource.ItemSet, bonus.Modifiers);
                    }
                }
            }
        }

        private void OnStatChanged(Entity entity, StatChangedEvent e)
        {
            _derivedStatsCalculator.RecalculateDerivedStats(entity, e);
        }

        private void OnDamageApplied(DamageAppliedEvent e)
        {
            var stateModule = e.Target.GetModule<RestrictionStateModule>();
            if (!stateModule.Has(RestrictionState.Dead) && e.Target.GetModule<HealthModule>().CurrentHealth <= 0)
            {
                stateModule.Add(RestrictionState.Dead);
                GlobalEventBus.Publish(new EntityDiedEvent(e.Target, e.Source));
            }
        }

        private void OnInventoryChanged(Entity entity, InventoryChangedEvent e)
        {
            var statModule = entity.GetModule<StatModule>();

            using (statModule.Stats.BeginTransaction())
            {
                var source = StatModifierSource.FromInventorySlot(e.Slot.Index);

                statModule.RemoveModifiers(source);

                if (e.Kind != InventoryChangeKind.Removed && e.Item != null)
                {
                    AddWeightModifierFromItem(e.Item.Value, statModule, source);

                    var modifiers = ExtractStatModifiers(entity, e.Item.Value, ItemTrigger.WhileInInventory);
                    if (modifiers.Count > 0)
                    {
                        statModule.AddModifiers(source, modifiers);
                    }
                }
            }
        }

        private void OnStatusEffectChanged(Entity entity, StatusEffectChangedEvent e)
        {
            // Modifiers depend only on the definition, so charge or duration updates keep them
            if (e.Kind == StatusEffectChangeKind.Updated)
            {
                return;
            }

            var statModule = entity.GetModule<StatModule>();

            using (statModule.Stats.BeginTransaction())
            {
                var source = StatModifierSource.FromStatusEffect(e.StatusEffect.Definition.Id);

                statModule.RemoveModifiers(source);

                if (e.Kind == StatusEffectChangeKind.Added)
                {
                    statModule.AddModifiers(source, e.StatusEffect.Definition.StatModifiers);
                }
            }
        }

        private void OnLevelChanged(Entity entity, LevelChangedEvent levelChangedEvent)
        {
            var statModule = entity.GetModule<StatModule>();

            using (statModule.Stats.BeginTransaction())
            {
                statModule.RemoveModifiers(StatModifierSource.Level);
                statModule.AddModifiers(
                    StatModifierSource.Level,
                    Enumerable.Repeat(0, levelChangedEvent.NewLevel).SelectMany(_ => _levelingConfig.StatModifiersOnLevelUp));
            }
        }
    }

    public readonly struct EntityDiedEvent : IGlobalEvent
    {
        public readonly Entity Victim;
        public readonly Entity Killer;

        public EntityDiedEvent(Entity victim, Entity killer)
        {
            Victim = victim;
            Killer = killer;
        }
    }
}
