using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.StatusEffects;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Shared.Utils;
using VContainer;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class ControlSystem : EntitySystemBase, ITickSystem
    {
        private readonly IObjectResolver _resolver;

        // Provider requests apply in every restriction state, so a dead player keeps its control provider after a revive
        private readonly EntityQuery _anyStateQuery = new(RestrictionState.None, new[] { typeof(ControlModule) });

        protected override EntityQuery EntityQuery { get; } =
            new EntityQuery(
                RestrictionState.Disabled | RestrictionState.Dead,
                new[] { typeof(ControlModule) }
            );

        public ControlSystem(
            IGlobalEventBus globalEventBus,
            EntityRepository repository,
            IObjectResolver resolver) : base(globalEventBus, repository)
        {
            _resolver = resolver;

            TrackGlobalEvent<EntityDespawningEvent>(OnEntityDespawning);

            TrackEntityEvent<StatusEffectChangedEvent>(OnStatusEffectChanged);
            TrackEntityEvent<EntityRepositionedEvent>(OnEntityRepositioned);
            TrackEntityEvent<EntityAiToggleRequest>(OnEntityAiToggleRequested, _anyStateQuery);
            TrackEntityEvent<ControlProviderAddRequest>(OnControlProviderAddRequested, _anyStateQuery);
            TrackEntityEvent<ControlProviderRemoveRequest>(OnControlProviderRemoveRequested, _anyStateQuery);
            TrackEntityEvent<RestrictionStateChangedEvent>(OnRestrictionStateChanged, new(RestrictionState.Disabled));
            TrackEntityCreatedEvent(OnEntityCreated, false);
        }

        public void Tick(float delta)
        {
            IterateMatchingEntities(entity => TickEntity(entity, delta));
        }

        private void TickEntity(Entity entity, float delta)
        {
            var controlModule = entity.GetModule<ControlModule>();

            // Iterate backwards so removing a provider does not skip the next one
            for (int i = controlModule.Providers.Count - 1; i >= 0; i--)
            {
                if (!controlModule.Providers[i].IsAlive)
                {
                    controlModule.RemoveProvider(controlModule.Providers[i]);
                }
            }

            OptimizedOperationUtils.ClearTillNull(controlModule.RawControlProviders);
            OptimizedOperationUtils.ClearTillNull(controlModule.UniqueControlProviders);

            controlModule.RawControlProviders[0] = SelectBestControlProvider(controlModule, ControlMask.Move);
            controlModule.RawControlProviders[1] = SelectBestControlProvider(controlModule, ControlMask.Aim);
            controlModule.RawControlProviders[2] = SelectBestControlProvider(controlModule, ControlMask.Interact);

            OptimizedOperationUtils.CollectUnique(controlModule.RawControlProviders, controlModule.UniqueControlProviders);

            for (int i = 0; i < controlModule.UniqueControlProviders.Length; i++)
            {
                if (controlModule.UniqueControlProviders[i] == null)
                {
                    break;
                }

                controlModule.UniqueControlProviders[i].Tick(delta);
            }
        }

        private static IControlProvider SelectBestControlProvider(ControlModule controlModule, ControlMask mask)
        {
            IControlProvider best = null;
            var bestPriority = int.MinValue;

            for (int i = 0; i < controlModule.Providers.Count; i++)
            {
                var provider = controlModule.Providers[i];
                if (!provider.IsAlive)
                {
                    continue;
                }

                if ((provider.Mask & mask) == 0)
                {
                    continue;
                }

                var priority = (int)provider.Priority;
                if (priority > bestPriority || priority == bestPriority)
                {
                    best = provider;
                    bestPriority = priority;
                }
            }

            return best;
        }

        private void OnEntityCreated(Entity entity)
        {
            if (!EntityQuery.Match(entity))
            {
                return;
            }

            entity.SubscribeOnce<EntityViewBoundEvent>(e =>
            {
                if (entity.TryGetModule<WanderBehaviourModule>(out var wanderModule))
                {
                    wanderModule.AnchorPoint = entity.GetModule<SpatialModule>().Position;
                }
            });

            if (entity.TryGetModule<StatusEffectModule>(out var statusEffectModule))
            {
                foreach (var statusEffect in statusEffectModule.StatusEffects.GetStatusEffects())
                {
                    OnStatusEffectChanged(entity, new StatusEffectChangedEvent(new() { Kind = StatusEffectChangeKind.Added, StatusEffect = statusEffect }));
                }
            }
        }

        private void OnRestrictionStateChanged(Entity entity, RestrictionStateChangedEvent e)
        {
            if (e.State == RestrictionState.Dead && e.Kind == RestrictionStateChangeKind.Added)
            {
                ResetControl(entity);
            }
        }

        private void OnEntityDespawning(EntityDespawningEvent e)
        {
            ResetControl(e.Entity);
        }

        private void OnStatusEffectChanged(Entity entity, StatusEffectChangedEvent e)
        {
            if (!entity.TryGetModule<ControlModule>(out var controlModule))
            {
                return;
            }

            if (e.Kind == StatusEffectChangeKind.Added && e.StatusEffect.Definition.ControlProvider != null)
            {
                controlModule.SetProvider(
                    e.StatusEffect.Definition.Id,
                    e.StatusEffect.Definition.ControlProvider.CreateInstance(_resolver));
            }
            else if (e.Kind == StatusEffectChangeKind.Removed)
            {
                controlModule.RemoveProvider(e.StatusEffect.Definition.Id);
            }
        }

        private void OnEntityRepositioned(Entity entity, EntityRepositionedEvent e)
        {
            ResetControl(entity, true, false, true);

            if (entity.TryGetModule<WanderBehaviourModule>(out var wanderModule))
            {
                wanderModule.AnchorPoint = e.Position;
                wanderModule.CurrentPoint = null;
            }
        }

        private void OnEntityAiToggleRequested(Entity entity, EntityAiToggleRequest request)
        {
            ResetControl(entity, true, false, false);

            if (!entity.TryGetModule<ControlModule>(out var controlModule))
            {
                return;
            }

            foreach (var provider in controlModule.Providers)
            {
                if (provider is AiControlProvider aiProvider)
                {
                    aiProvider.SetEnabled(request.Enabled);
                    return;
                }
            }
        }

        private void OnControlProviderAddRequested(Entity entity, ControlProviderAddRequest request)
        {
            entity.GetModule<ControlModule>().AddProvider(request.Provider);
        }

        private void OnControlProviderRemoveRequested(Entity entity, ControlProviderRemoveRequest request)
        {
            entity.GetModule<ControlModule>().RemoveProvider(request.Provider);
        }

        private static void ResetControl(
            Entity entity,
            bool resetIntents = true,
            bool resetKeyedProviders = true,
            bool resetUnkeyedProviders = true)
        {
            if (resetIntents && entity.TryGetModule<IntentModule>(out var intentModule))
            {
                intentModule.ClearIntents();
            }

            if (entity.TryGetModule<ControlModule>(out var controlModule))
            {
                controlModule.ResetProviders(resetKeyedProviders, resetUnkeyedProviders);
            }
        }
    }

    public readonly struct EntityAiToggleRequest : IEntityEvent
    {
        public readonly bool Enabled;

        public EntityAiToggleRequest(bool enabled)
        {
            Enabled = enabled;
        }
    }

    public readonly struct ControlProviderAddRequest : IEntityEvent
    {
        public readonly IControlProvider Provider;

        public ControlProviderAddRequest(IControlProvider provider)
        {
            Provider = provider;
        }
    }

    public readonly struct ControlProviderRemoveRequest : IEntityEvent
    {
        public readonly IControlProvider Provider;

        public ControlProviderRemoveRequest(IControlProvider provider)
        {
            Provider = provider;
        }
    }
}
