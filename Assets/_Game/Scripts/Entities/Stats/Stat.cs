using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Shared;
using Assets._Game.Scripts.Shared.Attributes;
using System;
using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Assets._Game.Scripts.Entities.Stats
{
    public sealed class Stat
    {
        private const float MinMultiplier = 0f;
        private const float MaxMultiplier = 10f;

        private readonly List<(StatModifierSource Source, StatModifier Modifier)> _modifiers = new();
        [NoAutoStaticsCleanup]
        private static readonly Comparison<(StatModifierSource Source, StatModifier Modifier)> ModifierComparison =
            (a, b) =>
            {
                int comparison = ((int)a.Modifier.Stage).CompareTo((int)b.Modifier.Stage);
                if (comparison != 0)
                {
                    return comparison;
                }

                return a.Modifier.Priority.CompareTo(b.Modifier.Priority);
            };

        public Stat(float baseValue)
        {
            BaseValue = baseValue;
        }

        public IEnumerable<(StatModifierSource Source, StatModifier Modifier)> Modifiers => _modifiers;

        public float BaseValue { get; private set; }

        public void SetBase(float value)
        {
            BaseValue = value;
        }

        public void AddModifier(StatModifierSource source, StatModifier modifier)
        {
            // Keep the list sorted by Stage then Priority; equal entries keep insertion order, so the last added of equal-priority overrides wins
            var entry = (source, modifier);
            var index = _modifiers.Count;
            while (index > 0 && ModifierComparison(_modifiers[index - 1], entry) > 0)
            {
                index--;
            }

            _modifiers.Insert(index, entry);
        }

        public int RemoveBySource(StatModifierSource source)
        {
            return _modifiers.RemoveAll(e => Equals(e.Source, source));
        }

        public float Calculate()
        {
            float value = BaseValue;

            float addAccumulated = 0f;
            float multiplyAccumulated = 0f;
            float postMultiplyAccumulated = 0f;

            float? overrideValue = null;
            float? clampMin = null;
            float? clampMax = null;

            foreach (var (_, modifier) in _modifiers)
            {
                // You can switch on stage explicitly; easiest is switch by Op + Stage.
                switch (modifier.Stage)
                {
                    case StatStage.PreAdd:
                    case StatStage.Add:
                        if (modifier.Operation != StatOperation.Add)
                        {
                            throw new InvalidOperationException($"Stage {StatStage.Add} expects operation {StatOperation.Add}");
                        }

                        addAccumulated += modifier.Value;
                        break;

                    case StatStage.Multiply:
                        if (modifier.Operation != StatOperation.Multiply)
                        {
                            throw new InvalidOperationException($"Stage {StatStage.Multiply} expects operation {StatOperation.Multiply}");
                        }

                        multiplyAccumulated += modifier.Value;
                        break;

                    case StatStage.PostMultiply:
                        if (modifier.Operation != StatOperation.Multiply)
                        {
                            throw new InvalidOperationException($"Stage {StatStage.PostMultiply} expects operation {StatOperation.Multiply}");
                        }

                        postMultiplyAccumulated += modifier.Value;
                        break;

                    case StatStage.Override:
                        if (modifier.Operation != StatOperation.Override)
                        {
                            throw new InvalidOperationException($"Stage {StatStage.Override} expects operation {StatOperation.Override}");
                        }

                        overrideValue = modifier.Value; // last wins by priority
                        break;

                    case StatStage.Clamp:
                        if (modifier.Operation == StatOperation.ClampMin)
                        {
                            clampMin = clampMin.HasValue ? Math.Max(clampMin.Value, modifier.Value) : modifier.Value;
                        }
                        else if (modifier.Operation == StatOperation.ClampMax)
                        {
                            clampMax = clampMax.HasValue ? Math.Min(clampMax.Value, modifier.Value) : modifier.Value;
                        }
                        else
                        {
                            throw new InvalidOperationException($"Stage {StatStage.Clamp} expects operation {StatOperation.ClampMin} or {StatOperation.ClampMax}");
                        }

                        break;
                }
            }

            // Apply pipeline
            value += addAccumulated;
            var multiplier = 1f + multiplyAccumulated;
            value *= Mathf.Clamp(multiplier, MinMultiplier, MaxMultiplier);
            value *= (1f + postMultiplyAccumulated);

            if (overrideValue.HasValue)
            {
                value = overrideValue.Value;
            }

            if (clampMin.HasValue)
            {
                value = Math.Max(value, clampMin.Value);
            }

            if (clampMax.HasValue)
            {
                value = Math.Min(value, clampMax.Value);
            }

            return value;
        }
    }

    public enum StatId
    {
        [EnumDescription("Vision Range")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        VisionRange = 100,

        [EnumDescription("Maximum HP")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        HpMax = 200,
        //[StatRestriction(StatRestrictionType.NonNegative)]
        //[StatRestriction(StatRestrictionType.ForbidModifiers)]
        //[StatRestriction(StatRestrictionType.NotGreaterThan, StatId.HpMax)]
        //HpCurrent = 210,
        [EnumDescription("HP Regeneration")]
        HpRegeneration = 220,

        [EnumDescription("Movement Speed")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        MoveSpeed = 300,

        [EnumDescription("Physical Attack")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        PhysicalAttack = 310,
        [EnumDescription("Physical Crit Chance")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        [StatRestriction(StatRestrictionType.NotGreaterThan, 1)]
        PhysicalCritChance = 315,
        [EnumDescription("Physical Crit Multiplier")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        PhysicalCritMultiplier = 316,
        [EnumDescription("Physical Attack Speed")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        PhysicalAttackSpeed = 320,
        [EnumDescription("Physical Action Delay")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        PhysicalActionDelay = 325,
        [EnumDescription("Physical Range Multiplier")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        PhysicalRangeMultiplier = 327,
        [EnumDescription("Physical Armor")]
        PhysicalDefence = 330,

        [EnumDescription("Magical Attack")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        MagicalAttack = 360,
        [EnumDescription("Magical Crit Chance")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        [StatRestriction(StatRestrictionType.NotGreaterThan, 1)]
        MagicalCritChance = 365,
        [EnumDescription("Magical Crit Multiplier")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        MagicalCritMultiplier = 366,
        [EnumDescription("Magical Attack Speed")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        MagicalAttackSpeed = 370,
        [EnumDescription("Magical Action Delay")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        MagicalActionDelay = 375,
        [EnumDescription("Magical Armor")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        MagicalDefence = 380,

        [EnumDescription("Strength")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        Strength = 400,
        [EnumDescription("Agility")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        Agility = 410,

        [EnumDescription("Carry Weight")]
        CarryWeight = 500,
        [EnumDescription("Carry Weight Max")]
        CarryWeightMax = 510,

        [EnumDescription("Size Scale")]
        [StatRestriction(StatRestrictionType.NonNegative)]
        SizeScale = 1000,
    }

    public enum StatStage
    {
        // base -> (preAdd) -> (add) -> (mul) -> (postMul) -> (override) -> clamp
        PreAdd = 10,        // +X to Base
        Add = 20,           // +X
        Multiply = 30,      // +(X) to multiplier, e.g. 0.1 = +10%
        PostMultiply = 40,  // global multiplier
        Override = 50,      // set to X
        Clamp = 60          // restriction: min/max/softcap
    }

    public enum StatOperation
    {
        Add = 10,        // +X
        Multiply = 20,   // +(X) to multiplier, e.g. 0.1 = +10%
        Override = 30,   // set to X (last wins by priority)
        ClampMin = 40,
        ClampMax = 50
    }

    [Serializable]
    public struct StatModifier
    {
        [field: SerializeField]
        public StatId Stat { get; private set; }
        [field: SerializeField]
        public StatStage Stage { get; private set; }
        [field: SerializeField]
        public StatOperation Operation { get; private set; }
        [field: SerializeField]
        public float Value { get; private set; }
        [field: SerializeField]
        public int Priority { get; private set; }

        public StatModifier(StatId stat, StatStage stage, StatOperation operation, float value, int priority = 0)
        {
            Stat = stat;
            Stage = stage;
            Operation = operation;
            Value = value;
            Priority = priority;
        }

        public override readonly string ToString()
        {
            return $"StatModifier({Stat}, {Stage}, {Operation}, {Value}, {Priority})";
        }

        public readonly bool CanCombineWith(StatModifier other)
        {
            return Stat == other.Stat && Stage == other.Stage && Operation == other.Operation && Priority == other.Priority;
        }

        public static StatModifier operator +(StatModifier left, StatModifier right)
        {
            if (!left.CanCombineWith(right))
            {
                SLog.Warn($"Uncombinable stat modifiers: {left} and {right}. Returning {left}.");
                return left;
            }

            return new(left.Stat, left.Stage, left.Operation, left.Value + right.Value, left.Priority);
        }

        public static StatModifier operator -(StatModifier left, StatModifier right)
        {
            if (!left.CanCombineWith(right))
            {
                SLog.Warn($"Uncombinable stat modifiers: {left} and {right}. Returning {left}.");
                return left;
            }

            return new(left.Stat, left.Stage, left.Operation, left.Value - right.Value, left.Priority);
        }
    }

    public readonly struct StatModifierSource : IEquatable<StatModifierSource>
    {
        public StatModifierSourceType Type { get; }
        public object Key { get; }

        private StatModifierSource(StatModifierSourceType type, object key)
        {
            Type = type;
            Key = key;
        }

        // Factory

        public static StatModifierSource FromEquipmentSlot(EquipmentSlotKey slot)
            => new(StatModifierSourceType.EquipmentSlot, slot);

        public static StatModifierSource FromInventorySlot(int slotIndex)
            => new(StatModifierSourceType.InventorySlot, slotIndex);

        public static StatModifierSource FromStatusEffect(string effectId)
            => new(StatModifierSourceType.StatusEffect, effectId);

        [NoAutoStaticsCleanup]
        public static StatModifierSource ItemSet { get; }
            = new(StatModifierSourceType.ItemSet, 0);

        [NoAutoStaticsCleanup]
        public static StatModifierSource Derived { get; }
            = new(StatModifierSourceType.Derived, 0);

        [NoAutoStaticsCleanup]
        public static StatModifierSource Level { get; }
            = new(StatModifierSourceType.Level, 0);

        // Equality

        public bool Equals(StatModifierSource other)
        {
            if (Type != other.Type)
            {
                return false;
            }

            return Equals(Key, other.Key);
        }

        public override bool Equals(object obj)
            => obj is StatModifierSource other && Equals(other);

        public override int GetHashCode()
            => HashCode.Combine((int)Type, Key);

        public static bool operator ==(StatModifierSource left, StatModifierSource right)
            => left.Equals(right);

        public static bool operator !=(StatModifierSource left, StatModifierSource right)
            => !left.Equals(right);

        public override string ToString()
            => $"{Type}:{Key}";
    }

    public enum StatModifierSourceType
    {
        EquipmentSlot,
        InventorySlot,
        StatusEffect,
        ItemSet,
        Derived,
        Level,
    }

    [AttributeUsage(AttributeTargets.Field, AllowMultiple = true)]
    public class StatRestrictionAttribute : Attribute
    {
        public StatRestrictionAttribute(StatRestrictionType restriction, object parameter = null)
        {
            Restriction = restriction;
            Parameter = parameter;
        }

        public StatRestrictionType Restriction { get; }
        public object Parameter { get; }
    }

    public enum StatRestrictionType
    {
        None = 0,
        NonNegative = 10,
        ForbidModifiers = 20,
        NotGreaterThan = 30,
    }
}
