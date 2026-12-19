using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Infrastructure.Systems.GameAnalytics;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class LevelingSystem : EntitySystemBase
    {
        private readonly LevelingConfig _levelingConfig;

        protected override EntityQuery EntityQuery { get; } =
            new EntityQuery(
                RestrictionState.Disabled | RestrictionState.Dead,
                new[] { typeof(LevelingModule) }
            );

        public LevelingSystem(
            IGlobalEventBus globalEventBus,
            EntityRepository repository,
            LevelingConfig levelingConfig) : base(globalEventBus, repository)
        {
            _levelingConfig = levelingConfig;

            TrackGlobalEvent<AddExperienceRequest>(OnAddExperienceRequested);
        }

        private void OnAddExperienceRequested(AddExperienceRequest e)
        {
            if (e.Target == null || !e.Target.TryGetModule(out LevelingModule targetLevelingModule))
            {
                return;
            }

            var resultingExperience = (long)(e.Experience * _levelingConfig.GetExperienceMultiplier(e.Source));

            if (e.SourceEntity != null && e.SourceEntity.TryGetModule(out LevelingModule sourceLevelingModule))
            {
                var levelDifference = sourceLevelingModule.Level - targetLevelingModule.Level;

                var perLevelRate = levelDifference < 0 ? _levelingConfig.ExperiencePenaltyForOverLeveling : _levelingConfig.ExperienceBonusForUnderLeveling;
                resultingExperience += (long)(perLevelRate * levelDifference * resultingExperience);
            }

            if (resultingExperience <= 0)
            {
                return;
            }

            targetLevelingModule.AddExperience(resultingExperience);
            GlobalEventBus.Publish(new GameAnalyticsEvent(AnalyticsEntryType.ExperienceGain, e.SourceEntity, e.Target, resultingExperience, e.Source.ToString()));
        }
    }

    public enum ExperienceSource
    {
        Kill,
        Quest,
    }

    public readonly struct AddExperienceRequest : IGlobalEvent
    {
        public Entity Target { get; }
        public long Experience { get; }
        public ExperienceSource Source { get; }
        /// <summary>Null when the experience does not come from an entity, as with quest rewards.</summary>
        public Entity SourceEntity { get; }

        public AddExperienceRequest(Entity target, long experience, ExperienceSource source, Entity sourceEntity = null)
        {
            Target = target;
            Experience = experience;
            Source = source;
            SourceEntity = sourceEntity;
        }
    }
}
