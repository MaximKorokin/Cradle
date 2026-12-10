using Assets._Game.Scripts.Entities.Interactions;
using Assets._Game.Scripts.Entities.Interactions.Steps;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Entities.Interactions
{
    /// <summary>
    /// Step that returns scripted statuses and records the calls it receives.
    /// </summary>
    public sealed class RecordingStep : IInteractionStep
    {
        private readonly string _name;
        private readonly List<string> _log;
        private readonly Queue<StepStatus> _statuses;

        public float LastDelta { get; private set; }

        public RecordingStep(string name, List<string> log, params StepStatus[] statuses)
        {
            _name = name;
            _log = log;
            _statuses = new Queue<StepStatus>(statuses);
        }

        public void Start(in InteractionContext context)
        {
            _log.Add($"{_name}.Start");
        }

        public StepStatus Tick(in InteractionContext context, float delta)
        {
            LastDelta = delta;
            _log.Add($"{_name}.Tick");
            return _statuses.Count > 1 ? _statuses.Dequeue() : _statuses.Peek();
        }

        public void Cancel(in InteractionContext context)
        {
            _log.Add($"{_name}.Cancel");
        }
    }
}
