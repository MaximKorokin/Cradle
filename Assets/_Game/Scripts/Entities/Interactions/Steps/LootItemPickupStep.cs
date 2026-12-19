using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;

namespace Assets._Game.Scripts.Entities.Interactions.Steps
{
    public sealed class LootItemPickupStep : IInteractionStep
    {
        private readonly IGlobalEventBus _globalEventBus;

        private bool _done;

        public LootItemPickupStep(IGlobalEventBus globalEventBus)
        {
            _globalEventBus = globalEventBus;
        }

        public void Start(in InteractionContext context)
        {
            _done = false;
        }

        public void Cancel(in InteractionContext context)
        {
            _done = true;
        }

        public StepStatus Tick(in InteractionContext context, float delta)
        {
            if (_done)
            {
                return StepStatus.Completed;
            }

            var pickedUp = false;
            _globalEventBus.Publish(new LootPickupRequest(context.Source, context.Target, result => pickedUp = result));
            if (!pickedUp)
            {
                return StepStatus.Failed;
            }

            _done = true;
            return StepStatus.Completed;
        }
    }
}
