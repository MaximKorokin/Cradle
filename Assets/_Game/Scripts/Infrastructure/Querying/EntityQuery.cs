using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using System;
using System.Collections.Generic;

namespace Assets._Game.Scripts.Infrastructure.Querying
{
    public readonly struct EntityQuery
    {
        public readonly bool HasData;

        private readonly RestrictionState _excludedRestrictions;
        private readonly Type[] _requiredModules;
        private readonly Type[] _excludedModules;
        private readonly List<Func<Entity, Entity, bool>> _predicates;

        public EntityQuery(
            RestrictionState excludedRestrictions = RestrictionState.None,
            Type[] requiredModules = null,
            Type[] excludedModules = null,
            Func<Entity, Entity, bool>[] predicates = null)
        {
            HasData = true;

            _excludedRestrictions = excludedRestrictions;
            _requiredModules = requiredModules;
            _excludedModules = excludedModules;
            _predicates = predicates == null ? new() : new(predicates);
        }

        public EntityQuery(EntityQueryData data)
        {
            HasData = true;

            _excludedRestrictions = data.ExcludedRestrictions;
            _excludedModules = new Type[0];
            _predicates = new();

            // TODO: handle TargetDeclaration.Projectile once projectiles exist
            var includeCreatures = data.IncludedTargetDeclarations.HasFlag(TargetDeclaration.Creature);
            var includeLoot = data.IncludedTargetDeclarations.HasFlag(TargetDeclaration.LootItem);
            _requiredModules = new Type[0];
            if (includeCreatures || includeLoot)
            {
                _predicates.Add((entity, self) =>
                    (includeCreatures && entity.HasModule(typeof(CreatureModule))) ||
                    (includeLoot && IsPickableLoot(entity, self)));
            }
        }

        // Loot matches when self is not given or can take at least part of it
        private static bool IsPickableLoot(Entity entity, Entity self)
        {
            if (!entity.TryGetModule<LootItemModule>(out var lootItemModule))
            {
                return false;
            }

            return self == null ||
                self.TryGetModule<InventoryModule>(out var inventoryModule) &&
                inventoryModule.Inventory.PreviewAdd(new(lootItemModule.ItemDefinition, null, lootItemModule.Amount)) > 0;
        }

        public bool Match(Entity entity, Entity self = null)
        {
            if (entity == null)
            {
                return false;
            }

            if (entity.TryGetModule<RestrictionStateModule>(out var restrictionModule))
            {
                if ((restrictionModule.State & _excludedRestrictions) != 0)
                {
                    return false;
                }
            }

            if (_requiredModules != null)
            {
                for (int i = 0; i < _requiredModules.Length; i++)
                {
                    if (!entity.HasModule(_requiredModules[i]))
                    {
                        return false;
                    }
                }
            }

            if (_excludedModules != null)
            {
                for (int i = 0; i < _excludedModules.Length; i++)
                {
                    if (entity.HasModule(_excludedModules[i]))
                    {
                        return false;
                    }
                }
            }

            if (_predicates != null)
            {
                for (int i = 0; i < _predicates.Count; i++)
                {
                    if (!_predicates[i](entity, self))
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
