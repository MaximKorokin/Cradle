using UnityEngine;

namespace Assets._Game.Scripts.Shared
{
    public class CooldownCounter
    {
        private float _lastUsedTime;

        public float Cooldown { get; set; }

        private float _cooldownDivider = 1;
        public float CooldownDivider
        {
            get => _cooldownDivider;
            set
            {
                if (value == 0)
                {
                    SLog.Error($"{nameof(CooldownDivider)}'s value can't be 0");
                    return;
                }
                _cooldownDivider = value;
            }
        }

        public float TimeSinceReset
        {
            get => Time.time - _lastUsedTime;
            set => _lastUsedTime = Time.time - value;
        }

        public CooldownCounter(float cooldown = 0)
        {
            Cooldown = cooldown;
            _lastUsedTime = float.MinValue;
        }

        public bool IsOver()
        {
            return Cooldown <= 0 || (TimeSinceReset >= Cooldown / CooldownDivider);
        }

        public bool TryReset()
        {
            var isOver = IsOver();
            if (isOver)
            {
                Reset();
            }
            return isOver;
        }

        public void Reset()
        {
            _lastUsedTime = Time.time;
        }
    }
}
