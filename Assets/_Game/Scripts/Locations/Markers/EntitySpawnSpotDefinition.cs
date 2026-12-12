using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Shared;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Assets._Game.Scripts.Locations.Markers
{
    [CreateAssetMenu(menuName = "Game/EntitySpawnSpotDefinition")]
    public class EntitySpawnSpotDefinition : GuidScriptableObject
    {
        [field: SerializeField]
        public EntitySpawnEntry[] Entities { get; private set; }
        [field: SerializeField]
        public float Radius { get; private set; }
        [field: SerializeField]
        public bool RespawnEnabled { get; private set; } = true;

        public EntitySpawnSpotRuntime CreateRuntime(string id, Vector2 localCenter)
        {
            return new(this, id, localCenter);
        }

        protected override void OnValidate()
        {
            base.OnValidate();

            var hashSet = new HashSet<string>();
            for (int i = 0; i < Entities.Length; i++)
            {
                var entityDefinition = Entities[i].EntityDefinition;
                if (entityDefinition == null)
                {
                    SLog.Error($"EntitySpawnSpotDefinition {name} has a null EntityDefinition at index {i} in its Entities array.");
                }
                else if (!hashSet.Add(entityDefinition.Id))
                {
                    SLog.Warn($"EntitySpawnSpotDefinition {name} has duplicate EntityDefinition '{entityDefinition.name}' at index {i} in its Entities array.");
                }
            }
        }
    }

    [Serializable]
    public struct EntitySpawnEntry
    {
        public EntityDefinition EntityDefinition;
        public float RespawnTime;
        public int Count;
    }

    public sealed class EntitySpawnSpotRuntime
    {
        private readonly EntitySpawnSpotDefinition _definition;
        private readonly Dictionary<string, (CooldownCounter Cooldown, bool IsSpawned, bool WasSpawned)[]> _slots;

        public string Id { get; }
        public IReadOnlyList<EntityDefinition> EntityDefinitions { get; }
        public Vector2 LocalCenter { get; }
        public float Radius => _definition.Radius;

        public EntitySpawnSpotRuntime(EntitySpawnSpotDefinition definition, string id, Vector2 localCenter)
        {
            _definition = definition;
            Id = id;
            // Duplicate entries share one list of slots, so each definition is listed once
            EntityDefinitions = _definition.Entities.Select(e => e.EntityDefinition).Distinct().ToList();
            LocalCenter = localCenter;

            _slots = new();
            for (int i = 0; i < _definition.Entities.Length; i++)
            {
                var entry = _definition.Entities[i];
                var slots = new (CooldownCounter Cooldown, bool IsSpawned, bool WasSpawned)[entry.Count];
                for (int j = 0; j < entry.Count; j++)
                {
                    slots[j] = (new CooldownCounter(entry.RespawnTime), false, false);
                }

                // Keep the slots of earlier entries for the same definition
                var entityDefinitionId = entry.EntityDefinition.Id;
                _slots[entityDefinitionId] = _slots.TryGetValue(entityDefinitionId, out var existing)
                    ? existing.Concat(slots).ToArray()
                    : slots;
            }
        }

        public int GetAvailableSpawnsAmount(string entityDefinitionId)
        {
            if (!ValidateEntityDefinitionId(entityDefinitionId))
            {
                return 0;
            }

            var slots = _slots[entityDefinitionId];
            var spawnsAmount = 0;

            for (int i = 0; i < slots.Length; i++)
            {
                if (IsAvailable(slots[i]))
                {
                    spawnsAmount++;
                }
            }

            return spawnsAmount;
        }

        public bool TryReserveSlot(string entityDefinitionId, out int slot)
        {
            slot = -1;
            if (!ValidateEntityDefinitionId(entityDefinitionId))
            {
                return false;
            }

            var slots = _slots[entityDefinitionId];

            for (int i = 0; i < slots.Length; i++)
            {
                if (IsAvailable(slots[i]))
                {
                    slots[i].IsSpawned = true;
                    slots[i].WasSpawned = true;
                    slot = i;
                    return true;
                }
            }

            return false;
        }

        public void ReleaseSlot(string entityDefinitionId, int slot)
        {
            if (!ValidateEntityDefinitionId(entityDefinitionId))
            {
                return;
            }

            var slots = _slots[entityDefinitionId];

            if (slot < 0 || slot >= slots.Length || !slots[slot].IsSpawned)
            {
                SLog.Error($"Spawn spot '{Id}' cannot release slot {slot} of entity definition '{entityDefinitionId}' because nothing is spawned in it.");
                return;
            }

            slots[slot].Cooldown.Reset();
            slots[slot].IsSpawned = false;
        }

        private bool IsAvailable((CooldownCounter Cooldown, bool IsSpawned, bool WasSpawned) slot)
        {
            if (slot.IsSpawned)
            {
                return false;
            }

            // Without respawn every slot spawns once
            return _definition.RespawnEnabled ? slot.Cooldown.IsOver() : !slot.WasSpawned;
        }

        private bool ValidateEntityDefinitionId(string entityDefinitionId)
        {
            if (!_slots.ContainsKey(entityDefinitionId))
            {
                SLog.Error($"EntitySpawnSpotRuntime for '{_definition.name}' does not contain an entry for EntityDefinition with ID '{entityDefinitionId}'.");
                return false;
            }
            return true;
        }
    }
}
