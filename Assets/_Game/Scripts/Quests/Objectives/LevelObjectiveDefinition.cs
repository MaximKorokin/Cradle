using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using System;

namespace Assets._Game.Scripts.Quests.Objectives
{
    [Serializable]
    public sealed class LevelObjectiveDefinition : ObjectiveDefinition
    {
        public override ObjectiveProgress CreateProgress()
        {
            return new LevelObjectiveProgress(this);
        }
    }

    public sealed class LevelObjectiveProgress : ObjectiveProgress<LevelObjectiveDefinition>
    {
        public LevelObjectiveProgress(LevelObjectiveDefinition definition) : base(definition)
        {
        }

        public override void Initialize(Entity entity)
        {
            base.Initialize(entity);

            if (entity.TryGetModule<LevelingModule>(out var levelingModule))
            {
                SetProgress(levelingModule.Level);
            }
        }

        public override void HandleEvent(IEvent e)
        {
            if (e is LevelChangedEvent levelChangedEvent)
            {
                SetProgress(levelChangedEvent.NewLevel);
            }
        }
    }
}
