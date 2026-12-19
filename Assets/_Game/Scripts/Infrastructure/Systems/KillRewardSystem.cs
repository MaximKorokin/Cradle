using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class KillRewardSystem : SystemBase
    {
        public KillRewardSystem(IGlobalEventBus globalEventBus) : base(globalEventBus)
        {
            TrackGlobalEvent<EntityDiedEvent>(OnEntityDied);
        }

        private void OnEntityDied(EntityDiedEvent e)
        {
            if (e.Victim.TryGetModule(out RestrictionStateModule restrictionStateModule) && restrictionStateModule.Has(RestrictionState.Disabled))
            {
                return;
            }

            if (!e.Victim.TryGetModule(out KillRewardModule rewardModule))
            {
                return;
            }

            GlobalEventBus.Publish(new AddExperienceRequest(e.Killer, rewardModule.Experience, ExperienceSource.Kill, e.Victim));

            if (!e.Victim.TryGetModule(out SpatialModule spatial))
            {
                return;
            }

            GlobalEventBus.Publish(new LootDropRequest(e.Victim, spatial.Position, rewardModule.LootTable));
        }
    }
}
