using Assets._Game.Scripts.Shared;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Game.Scripts.Entities.Stats
{
    public interface IStatsReadOnly
    {
        event Action<StatId> StatChanged;
        event Action Changed;

        IEnumerable<(StatId Id, float Base, float Final)> Enumerate();
        bool Has(StatId id);
        float Get(StatId id);
        float GetBase(StatId id);
    }

    public class StatsController : IStatsReadOnly
    {
        private readonly Dictionary<StatId, Stat> _stats = new();
        private readonly StatRegulator _statRegulator;
        private readonly List<StatId> _batchedChanges = new();
        private readonly HashSet<StatId> _batchedChangeSet = new();
        private int _batchDepth;

        public event Action<StatId> StatChanged;
        public event Action Changed;

        public StatsController(IEnumerable<(StatId Id, float BaseValue)> initial, StatRegulator statRegulator)
        {
            foreach (var (id, baseValue) in initial)
            {
                _stats[id] = new Stat(baseValue);
            }

            _statRegulator = statRegulator;
        }

        public IEnumerable<(StatId Id, float Base, float Final)> Enumerate()
        {
            foreach (var (id, stat) in _stats)
            {
                yield return (id, stat.BaseValue, _statRegulator.RegulateFinalValue(this, id, stat.Calculate()));
            }
        }

        public bool Has(StatId id)
        {
            return _stats.ContainsKey(id);
        }

        public float Get(StatId id)
        {
            if (!_stats.TryGetValue(id, out var s))
            {
                throw new KeyNotFoundException($"Stat not found: {id}");
            }

            // Modifiers cannot push the final value out of the stat restrictions
            return _statRegulator.RegulateFinalValue(this, id, s.Calculate());
        }

        public float GetBase(StatId id)
        {
            if (!_stats.TryGetValue(id, out var s))
            {
                throw new KeyNotFoundException($"Stat not found: {id}");
            }

            return s.BaseValue;
        }

        public void SetBase(StatId id, float value)
        {
            var s = GetOrCreate(id);

            // Compare with the regulated value: a value clamped to the current base is not a change
            _statRegulator.RegulateBeforeChange(this, id, ref value);
            if (Math.Abs(s.BaseValue - value) < 0.0001f)
            {
                return;
            }

            s.SetBase(value);

            _statRegulator.RegulateAfterChange(this, id);

            MarkChanged(id);
        }

        public void AddModifiers(StatModifierSource source, IEnumerable<StatModifier> modifiers)
        {
            foreach (var m in modifiers)
            {
                _statRegulator.RegulateModifier(this, m.Stat, m);

                var stat = GetOrCreate(m.Stat);
                stat.AddModifier(source, m);

                _statRegulator.RegulateAfterChange(this, m.Stat);

                MarkChanged(m.Stat);
            }
        }

        public IDisposable BeginTransaction()
        {
            _batchDepth++;
            return new TransactionScope(this);
        }

        public void RemoveModifiers(StatModifierSource source)
        {
            foreach (var kv in _stats)
            {
                var removed = kv.Value.RemoveBySource(source);
                if (removed > 0)
                {
                    _statRegulator.RegulateAfterChange(this, kv.Key);
                    MarkChanged(kv.Key);
                }
            }
        }

        public bool ContainsModifier(StatModifierSource source, StatModifier statModifier)
        {
            return _stats.TryGetValue(statModifier.Stat, out var stat) && stat.Modifiers.Contains((source, statModifier));
        }

        private Stat GetOrCreate(StatId id)
        {
            if (_stats.TryGetValue(id, out var s))
            {
                return s;
            }

            s = new Stat(0);
            _stats[id] = s;
            return s;
        }

        private void MarkChanged(StatId id)
        {
            if (_batchDepth > 0)
            {
                if (_batchedChangeSet.Add(id))
                {
                    _batchedChanges.Add(id);
                }

                return;
            }

            NotifyChanged(id);
        }

        private void EndBatch()
        {
            if (--_batchDepth > 0)
            {
                return;
            }

            var changedStats = _batchedChanges.ToArray();
            _batchedChanges.Clear();
            _batchedChangeSet.Clear();

            for (int i = 0; i < changedStats.Length; i++)
            {
                try
                {
                    NotifyChanged(changedStats[i]);
                }
                catch (Exception ex)
                {
                    SLog.Exception(ex);
                }
            }
        }

        private void NotifyChanged(StatId id)
        {
            StatChanged?.Invoke(id);
            Changed?.Invoke();
        }

        private sealed class TransactionScope : IDisposable
        {
            private StatsController _owner;

            public TransactionScope(StatsController owner)
            {
                _owner = owner;
            }

            public void Dispose()
            {
                _owner?.EndBatch();
                _owner = null;
            }
        }
    }
}
