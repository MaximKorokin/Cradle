namespace Assets._Game.Scripts.Entities.Control
{
    public abstract class TimedControlProvider : ControlProviderBase
    {
        public override bool IsPersisted => _timeLeft > 0f;

        private float _timeLeft;
        private bool _isCompleted;

        protected TimedControlProvider(float duration)
        {
            _timeLeft = duration;
        }

        public override void Tick(float delta)
        {
            if (_isCompleted)
            {
                return;
            }

            _timeLeft -= delta;
            if (IsPersisted)
            {
                OnTick(delta);
            }
            else
            {
                Complete();
            }
        }

        public override void Reset()
        {
            base.Reset();
            _timeLeft = 0f;
            // Ending early must undo what the provider applied, just like expiring
            Complete();
        }

        private void Complete()
        {
            if (_isCompleted || Entity == null)
            {
                return;
            }

            _isCompleted = true;
            OnComplete();
        }

        protected abstract void OnTick(float delta);

        protected abstract void OnComplete();
    }
}
