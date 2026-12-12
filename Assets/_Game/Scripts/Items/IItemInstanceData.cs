using Assets._Game.Scripts.Shared;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Assets._Game.Scripts.Items
{
    public interface IItemInstanceData
    {
        event Action<IItemInstanceData> Changed;

        bool TryGet<T>(out T value) where T : class, IItemInstanceData
        {
            if (this is T t)
            {
                value = t;
                return true;
            }

            value = null;
            return false;
        }

        string GetStackingKey();

        IItemInstanceData Clone();
    }

    [Serializable]
    public class EmptyInstanceData : IItemInstanceData
    {
        public event Action<IItemInstanceData> Changed { add { } remove { } }

        public string GetStackingKey()
        {
            return "";
        }

        public IItemInstanceData Clone()
        {
            return new EmptyInstanceData();
        }
    }

    [Serializable]
    public class CompositeInstanceData : IItemInstanceData
    {
        private readonly List<IItemInstanceData> _children;

        public event Action<IItemInstanceData> Changed;

        public IReadOnlyList<IItemInstanceData> Children => _children;

        public CompositeInstanceData(IEnumerable<IItemInstanceData> children)
        {
            if (children.Any(child => child is CompositeInstanceData))
            {
                SLog.Error($"Children of {nameof(CompositeInstanceData)} cannot contain composite instance data.");
            }

            _children = new List<IItemInstanceData>(children);
            foreach (var c in _children)
            {
                if (c != null)
                {
                    c.Changed += OnChildChanged;
                }
            }
        }

        bool IItemInstanceData.TryGet<T>(out T value)
        {
            foreach (var child in Children)
            {
                if (child.TryGet(out value))
                {
                    return true;
                }
            }

            value = null;
            return false;
        }

        public string GetStackingKey()
        {
            return string.Join(",", Children.OrderBy(child => child.GetType().Name).Select(child => child.GetStackingKey()));
        }

        public IItemInstanceData Clone()
        {
            // Children are mutable (e.g. enchant level), so each copy needs its own
            return new CompositeInstanceData(Children.Select(child => child?.Clone()).ToList());
        }

        private void OnChildChanged(IItemInstanceData child)
        {
            Changed?.Invoke(this);
        }
    }

    [Serializable]
    public class CooldownInstanceData : IItemInstanceData
    {
        public event Action<IItemInstanceData> Changed { add { } remove { } }

        public CooldownCounter CooldownCounter { get; private set; }

        public CooldownInstanceData(float cooldown)
        {
            CooldownCounter = new CooldownCounter(cooldown);
        }

        public string GetStackingKey()
        {
            return "";
        }

        public IItemInstanceData Clone()
        {
            var instanceData = new CooldownInstanceData(CooldownCounter.Cooldown);
            instanceData.CooldownCounter.TimeSinceReset = CooldownCounter.TimeSinceReset;
            return instanceData;
        }
    }

    [Serializable]
    public class EnchantInstanceData : IItemInstanceData
    {
        private int _level;

        public event Action<IItemInstanceData> Changed;

        public int Level
        {
            get => _level;
            set
            {
                if (_level == value)
                {
                    return;
                }

                _level = value;
                Changed?.Invoke(this);
            }
        }

        public EnchantInstanceData(int level)
        {
            _level = level;
        }

        public string GetStackingKey()
        {
            return Level.ToString();
        }

        public IItemInstanceData Clone()
        {
            return new EnchantInstanceData(Level);
        }
    }
}
