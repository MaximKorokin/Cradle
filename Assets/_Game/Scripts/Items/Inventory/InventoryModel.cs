using System;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Game.Scripts.Items.Inventory
{
    public sealed class InventoryModel : IItemContainer<InventorySlot>
    {
        private readonly ItemStack[] _slots;
        private readonly ItemStackFactory _itemStackFactory;
        private readonly Dictionary<int, Action<ItemStack>> _instanceDataSubscriptions = new();

        public event Action<InventoryChange> InventoryChanged;
        public event Action<InventorySlot> SlotChanged;
        public event Action Changed;

        public int Capacity => _slots.Length;

        public InventoryModel(int capacity, ItemStackFactory itemStackFactory)
        {
            if (capacity <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(capacity));
            }

            _slots = new ItemStack[capacity];
            _itemStackFactory = itemStackFactory;
        }

        public bool IsValidSlot(InventorySlot slot)
        {
            return slot.Index >= 0 && slot.Index < _slots.Length;
        }

        public ItemStackSnapshot? Get(InventorySlot slot)
        {
            if (!IsValidSlot(slot))
            {
                return null;
            }

            var s = _slots[slot.Index];
            if (s is null)
            {
                return null;
            }

            return s.Snapshot;
        }

        public ItemStackSnapshot? Get(long slot)
        {
            return Get(InventorySlot.FromInt64(slot));
        }

        public IEnumerable<(InventorySlot Slot, ItemStackSnapshot? Snapshot)> Enumerate()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                var s = _slots[i];
                yield return (new InventorySlot(i), s?.Snapshot);
            }
        }

        public void SortBy(Func<ItemStackSnapshot, object> keySelector)
        {
            if (keySelector == null)
            {
                throw new ArgumentNullException(nameof(keySelector));
            }

            var sortedStacks = _slots
                .Where(stack => stack != null)
                .OrderBy(stack => keySelector(stack.Snapshot))
                .ToArray();

            // sortedStacks skips empty slots, so pad it to the slot count before comparing with _slots
            var sortedSlots = new ItemStack[_slots.Length];
            Array.Copy(sortedStacks, sortedSlots, sortedStacks.Length);
            if (sortedSlots.SequenceEqual(_slots))
            {
                return;
            }

            var previousSlots = (ItemStack[])_slots.Clone();

            for (int i = 0; i < _slots.Length; i++)
            {
                UnsubscribeSlot(i);
            }

            Array.Copy(sortedSlots, _slots, _slots.Length);

            for (int i = 0; i < _slots.Length; i++)
            {
                SubscribeSlot(i);
            }

            for (int i = 0; i < _slots.Length; i++)
            {
                if (ReferenceEquals(previousSlots[i], _slots[i]))
                {
                    continue;
                }

                var kind = previousSlots[i] == null
                    ? InventoryChangeKind.Added
                    : _slots[i] == null ? InventoryChangeKind.Removed : InventoryChangeKind.Replaced;
                var item = kind == InventoryChangeKind.Removed ? previousSlots[i].Snapshot : _slots[i].Snapshot;
                var slot = new InventorySlot(i);
                InventoryChanged?.Invoke(new(slot, kind, item));
                SlotChanged?.Invoke(slot);
            }

            Changed?.Invoke();
        }

        public int Count(ItemKey key)
        {
            var total = 0;
            foreach (var (_, snapshot) in Enumerate())
            {
                if (snapshot != null && snapshot.Value.Key.Equals(key))
                {
                    total += snapshot.Value.Amount;
                }
            }

            return total;
        }

        public int Add(ItemStackSnapshot snapshot, AddPolicy policy = AddPolicy.StackThenEmpty)
        {
            if (snapshot.Definition == null)
            {
                throw new ArgumentNullException(nameof(snapshot.Definition));
            }

            if (snapshot.Amount <= 0 || snapshot.Definition.MaxAmount <= 0)
            {
                return 0;
            }

            var key = ItemKey.From(snapshot.Definition, snapshot.InstanceData);
            var remaining = snapshot.Amount;
            var added = 0;

            if (policy is AddPolicy.StackThenEmpty or AddPolicy.StackOnly)
            {
                // fill existing stacks
                for (int i = 0; i < _slots.Length && remaining > 0; i++)
                {
                    var s = _slots[i];
                    if (s is null)
                    {
                        continue;
                    }

                    if (!s.CanStackWith(key))
                    {
                        continue;
                    }

                    var a = s.AddUpTo(remaining);
                    if (a > 0)
                    {
                        remaining -= a;
                        added += a;
                        var slot = new InventorySlot(i);
                        InventoryChanged?.Invoke(new(slot, InventoryChangeKind.Updated, s.Snapshot));
                        SlotChanged?.Invoke(slot);
                        Changed?.Invoke();
                    }
                }
            }

            if (policy is AddPolicy.StackOnly)
            {
                return added;
            }

            if (policy is AddPolicy.EmptyOnly or AddPolicy.StackThenEmpty)
            {
                // place new stacks into empty slots (can require multiple slots)
                for (int i = 0; i < _slots.Length && remaining > 0; i++)
                {
                    if (_slots[i] is not null)
                    {
                        continue;
                    }

                    var put = Math.Min(snapshot.Definition.MaxAmount, remaining);
                    UnsubscribeSlot(i);
                    _slots[i] = _itemStackFactory.Create(snapshot.Definition.Id, snapshot.InstanceData, put);
                    SubscribeSlot(i);
                    remaining -= put;
                    added += put;
                    var slot = new InventorySlot(i);
                    InventoryChanged?.Invoke(new(slot, InventoryChangeKind.Added, _slots[i].Snapshot));
                    SlotChanged?.Invoke(slot);
                    Changed?.Invoke();
                }
            }

            return added;
        }

        public int AddToSlot(InventorySlot slot, ItemStackSnapshot snapshot)
        {
            if (snapshot.Definition == null)
            {
                throw new ArgumentNullException(nameof(snapshot.Definition));
            }

            if (!IsValidSlot(slot))
            {
                return 0;
            }

            if (snapshot.Amount <= 0 || snapshot.Definition.MaxAmount <= 0)
            {
                return 0;
            }

            var key = ItemKey.From(snapshot.Definition, snapshot.InstanceData);
            var s = _slots[slot.Index];

            if (s is null)
            {
                var put = Math.Min(snapshot.Definition.MaxAmount, snapshot.Amount);
                UnsubscribeSlot(slot.Index);
                _slots[slot.Index] = _itemStackFactory.Create(snapshot.Definition.Id, snapshot.InstanceData, put);
                SubscribeSlot(slot.Index);
                InventoryChanged?.Invoke(new(slot, InventoryChangeKind.Added, _slots[slot.Index].Snapshot));
                SlotChanged?.Invoke(slot);
                Changed?.Invoke();
                return put;
            }

            if (!s.CanStackWith(key))
            {
                return 0;
            }

            var added = s.AddUpTo(snapshot.Amount);
            if (added > 0)
            {
                InventoryChanged?.Invoke(new(slot, InventoryChangeKind.Updated, s.Snapshot));
                SlotChanged?.Invoke(slot);
                Changed?.Invoke();
            }

            return added;
        }

        public int AddToSlot(long slot, ItemStackSnapshot snapshot)
        {
            return AddToSlot(InventorySlot.FromInt64(slot), snapshot);
        }

        public int Remove(ItemKey key, int amount)
        {
            if (amount <= 0)
            {
                return 0;
            }

            var remaining = amount;
            var removed = 0;

            // Remove from any stacks that match the key
            for (int i = 0; i < _slots.Length && remaining > 0; i++)
            {
                var s = _slots[i];
                if (s is null)
                {
                    continue;
                }

                if (!s.Key.Equals(key))
                {
                    continue;
                }

                var r = s.RemoveUpTo(remaining);
                if (r > 0)
                {
                    remaining -= r;
                    removed += r;

                    var slot = new InventorySlot(i);
                    if (s.Amount == 0)
                    {
                        UnsubscribeSlot(i);
                        _slots[i] = null;
                        InventoryChanged?.Invoke(new(slot, InventoryChangeKind.Removed, s.Snapshot));
                    }
                    else
                    {
                        InventoryChanged?.Invoke(new(slot, InventoryChangeKind.Updated, s.Snapshot));
                    }

                    SlotChanged?.Invoke(slot);
                    Changed?.Invoke();
                }
            }

            return removed;
        }

        public int RemoveFromSlot(InventorySlot slot, int amount)
        {
            if (!IsValidSlot(slot))
            {
                return 0;
            }

            if (amount <= 0)
            {
                return 0;
            }

            var s = _slots[slot.Index];
            if (s is null)
            {
                return 0;
            }

            var removed = s.RemoveUpTo(amount);
            if (removed > 0)
            {
                if (s.Amount == 0)
                {
                    UnsubscribeSlot(slot.Index);
                    _slots[slot.Index] = null;
                    InventoryChanged?.Invoke(new(slot, InventoryChangeKind.Removed, s.Snapshot));
                }
                else
                {
                    InventoryChanged?.Invoke(new(slot, InventoryChangeKind.Updated, s.Snapshot));
                }

                SlotChanged?.Invoke(slot);
                Changed?.Invoke();
            }

            return removed;
        }

        public int RemoveFromSlot(long slot, int amount)
        {
            return RemoveFromSlot(InventorySlot.FromInt64(slot), amount);
        }

        public int PreviewAdd(ItemStackSnapshot snapshot, AddPolicy policy = AddPolicy.StackThenEmpty)
        {
            if (snapshot.Definition == null)
            {
                throw new ArgumentNullException(nameof(snapshot.Definition));
            }

            if (snapshot.Amount <= 0 || snapshot.Definition.MaxAmount <= 0)
            {
                return 0;
            }

            var key = ItemKey.From(snapshot.Definition, snapshot.InstanceData);
            var remaining = snapshot.Amount;
            var canAdd = 0;

            if (policy is AddPolicy.StackThenEmpty or AddPolicy.StackOnly)
            {
                foreach (var s in _slots)
                {
                    if (remaining <= 0)
                    {
                        break;
                    }

                    if (s is null)
                    {
                        continue;
                    }

                    if (!s.CanStackWith(key))
                    {
                        continue;
                    }

                    var space = s.Definition.MaxAmount - s.Amount;
                    if (space <= 0)
                    {
                        continue;
                    }

                    var take = Math.Min(space, remaining);
                    remaining -= take;
                    canAdd += take;
                }
            }

            if (policy is AddPolicy.StackOnly)
            {
                return canAdd;
            }

            if (policy is AddPolicy.EmptyOnly or AddPolicy.StackThenEmpty)
            {
                foreach (var s in _slots)
                {
                    if (remaining <= 0)
                    {
                        break;
                    }

                    if (s is not null)
                    {
                        continue;
                    }

                    var take = Math.Min(snapshot.Definition.MaxAmount, remaining);
                    remaining -= take;
                    canAdd += take;
                }
            }

            return canAdd;
        }

        public int PreviewAddToSlot(InventorySlot slot, ItemStackSnapshot snapshot)
        {
            if (snapshot.Definition == null)
            {
                throw new ArgumentNullException(nameof(snapshot.Definition));
            }

            if (snapshot.Amount <= 0 || snapshot.Definition.MaxAmount <= 0)
            {
                return 0;
            }

            if (!IsValidSlot(slot))
            {
                return 0;
            }

            var existing = _slots[slot.Index];

            // Empty slot, can put a new stack
            if (existing is null)
            {
                return Math.Min(snapshot.Definition.MaxAmount, snapshot.Amount);
            }

            // Slot is taken, checking that can stack
            var key = ItemKey.From(snapshot.Definition, snapshot.InstanceData);
            if (!existing.CanStackWith(key))
            {
                return 0;
            }

            var space = Math.Max(0, existing.Definition.MaxAmount - existing.Amount);
            return Math.Min(space, snapshot.Amount);
        }

        public int PreviewAddToSlot(long slot, ItemStackSnapshot snapshot)
        {
            var inventorySlot = InventorySlot.FromInt64(slot);
            return PreviewAddToSlot(inventorySlot, snapshot);
        }

        // Utility: swap stacks (UI drag-drop inside inventory)
        public bool Swap(InventorySlot a, InventorySlot b)
        {
            if (!IsValidSlot(a) || !IsValidSlot(b) || a.Index == b.Index)
            {
                return false;
            }

            // Unsubscribe old handlers, swap, then resubscribe so handlers report correct slot
            UnsubscribeSlot(a.Index);
            UnsubscribeSlot(b.Index);
            (_slots[a.Index], _slots[b.Index]) = (_slots[b.Index], _slots[a.Index]);
            SubscribeSlot(a.Index);
            SubscribeSlot(b.Index);
            InventoryChanged?.Invoke(new(a, InventoryChangeKind.Replaced, _slots[a.Index]?.Snapshot));
            InventoryChanged?.Invoke(new(b, InventoryChangeKind.Replaced, _slots[b.Index]?.Snapshot));
            SlotChanged?.Invoke(a);
            SlotChanged?.Invoke(b);
            Changed?.Invoke();
            return true;
        }

        private void SubscribeSlot(int index)
        {
            var slot = _slots[index];
            if (slot is null)
            {
                return;
            }

            UnsubscribeSlot(index);

            void Handler(ItemStack stack)
            {
                var slot = new InventorySlot(index);
                InventoryChanged?.Invoke(new(slot, InventoryChangeKind.Updated, stack.Snapshot));
                SlotChanged?.Invoke(slot);
                Changed?.Invoke();
            }

            slot.InstanceDataChanged += Handler;
            _instanceDataSubscriptions[index] = Handler;
        }

        private void UnsubscribeSlot(int index)
        {
            if (_instanceDataSubscriptions.TryGetValue(index, out var handler))
            {
                var s = _slots[index];
                if (s != null)
                {
                    s.InstanceDataChanged -= handler;
                }

                _instanceDataSubscriptions.Remove(index);
            }
        }
    }

    public readonly struct InventoryChange
    {
        public readonly InventorySlot Slot;
        public readonly InventoryChangeKind Kind;
        public readonly ItemStackSnapshot? Item;

        public InventoryChange(
            InventorySlot slot,
            InventoryChangeKind kind,
            ItemStackSnapshot? item)
        {
            Slot = slot;
            Kind = kind;
            Item = item;
        }
    }

    public enum InventoryChangeKind
    {
        /// <summary>Slot was empty</summary>
        Added,
        /// <summary>Slot is now empty</summary>
        Removed,
        /// <summary>Slot was item and now other item</summary>
        Replaced,
        /// <summary>Slot item updated</summary>
        Updated
    }
}
