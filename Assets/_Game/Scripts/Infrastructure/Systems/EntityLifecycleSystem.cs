using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Locations;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class EntityLifecycleSystem : EntitySystemBase, ITickSystem
    {
        private readonly EntityFactory _entityFactory;
        private readonly EntityViewService _entityViewService;

        private readonly NewGameConfig _newGameConfig;
        private readonly LocationCatalog _locationCatalog;
        
        protected override EntityQuery EntityQuery { get; } = new(RestrictionState.Disabled, new[] { typeof(DespawnModule) });

        public EntityLifecycleSystem(
            IGlobalEventBus globalEventBus,
            EntityRepository repository,
            EntityFactory entityFactory,
            EntityViewService entityViewService,
            NewGameConfig newGameConfig,
            LocationCatalog locationCatalog) : base(globalEventBus, repository)
        {
            _entityFactory = entityFactory;
            _entityViewService = entityViewService;

            _newGameConfig = newGameConfig;
            _locationCatalog = locationCatalog;
            
            TrackGlobalEvent<SpawnEntityRequest>(OnEntitySpawnRequested);
            TrackGlobalEvent<DespawnEntityRequest>(OnEntityDespawnRequested);

            TrackEntityEvent<RestrictionStateChangedEvent>(OnRestrictionStateChanged);
            TrackEntityCreatedEvent(OnEntityCreated, false);
        }

        public void Tick(float delta)
        {
            IterateMatchingEntities(TickEntity);
        }

        private void TickEntity(Entity entity)
        {
            if (entity.GetModule<DespawnModule>().IsExpired)
            {
                GlobalEventBus.Publish(new DespawnEntityRequest(entity));
            }
        }

        private void OnEntityCreated(Entity entity)
        {
            if (entity.TryGetModule<DespawnModule>(out var module))
            {
                if (module.Trigger == DespawnCounterStartTrigger.OnSpawn)
                {
                    module.StartDespawnTime = Time.time;
                }
                else if (module.Trigger == DespawnCounterStartTrigger.OnDeath)
                {
                    module.StartDespawnTime = null;
                }
            }
        }

        private void OnRestrictionStateChanged(Entity entity, RestrictionStateChangedEvent e)
        {
            if (e.State == RestrictionState.Dead && e.Kind == RestrictionStateChangeKind.Added)
            {
                if (entity.TryGetModule<DespawnModule>(out var module))
                {
                    if (module.Trigger == DespawnCounterStartTrigger.OnDeath)
                    {
                        module.StartDespawnTime = Time.time;
                    }
                }
            }
        }

        private void OnEntitySpawnRequested(SpawnEntityRequest request)
        {
            // 1) Create entity with modules defined in the definition
            var entity = _entityFactory.Create(request.EntityDefinition);

            // 2) Apply any additional pre-add initialization logic (e.g. add more modules, set up module state, etc.)
            if (request.PreInitializers != null)
            {
                for (int i = 0; i < request.PreInitializers.Length; i++)
                {
                    request.PreInitializers[i].PreInitialize(entity);
                }
            }

            // 3) Initialize all modules (this will run the logic in the modules that depends on other modules being present
            foreach (var module in entity.Modules)
            {
                module.Initialize();
            }

            // 4) Add entity to repository so it can be found by other systems and modules
            EntityRepository.Add(entity);

            // 5) Apply post-add initialization logic (the entity is already observable through the repository)
            if (request.PostInitializers != null)
            {
                for (int i = 0; i < request.PostInitializers.Length; i++)
                {
                    request.PostInitializers[i].PostInitialize(entity);
                }
            }

            entity.MarkCreated();

            // 6) Spawn view for the entity
            _entityViewService.SpawnEntityView(entity);

            // 7) Transit entity to location
            var locationModule = entity.GetModule<LocationModule>();
            if (!string.IsNullOrWhiteSpace(locationModule.CurrentLocationId))
            {
                var location = _locationCatalog.Get(locationModule.CurrentLocationId);
                GlobalEventBus.Publish(new LocationTransitionRequest(entity.Id, new LocationTransitionData(location)));
            }
            else if (!string.IsNullOrWhiteSpace(request.LocationId))
            {
                var location = _locationCatalog.Get(request.LocationId);
                GlobalEventBus.Publish(new LocationTransitionRequest(entity.Id, new LocationTransitionData(location)));
            }
            else
            {
                GlobalEventBus.Publish(new LocationTransitionRequest(entity.Id, _newGameConfig.LocationTransitionDefinition.TransitionData));
            }

            // 8) Reposition entity
            if (request.Position.HasValue)
            {
                entity.Publish(new EntityRepositionRequest(request.Position.Value));
            }

            // 9) Publish entity spawned event
            GlobalEventBus.Publish(new EntitySpawnedEvent(entity));
        }

        private void OnEntityDespawnRequested(DespawnEntityRequest request)
        {
            GlobalEventBus.Publish(new EntityDespawningEvent(request.Entity));

            var stateModule = request.Entity.GetModule<RestrictionStateModule>();
            stateModule.Add(RestrictionState.Disabled);

            _entityViewService.DespawnEntityView(request.Entity);
            // For now entity does not exist if it does not have view
            // There will be a big TODO in the future if this will change
            EntityRepository.Remove(request.Entity.Id);
        }
    }

    public readonly struct SpawnEntityRequest : IGlobalEvent
    {
        public readonly EntityDefinition EntityDefinition;
        public readonly string LocationId;
        public readonly Vector2? Position;
        public readonly IEntityPreInitializer[] PreInitializers;
        public readonly IEntityPostInitializer[] PostInitializers;

        public SpawnEntityRequest(
            EntityDefinition entityDefinition,
            string locationId,
            Vector2? position,
            IEntityPreInitializer[] preInitializers = null,
            IEntityPostInitializer[] postInitializers = null)
        {
            EntityDefinition = entityDefinition;
            LocationId = locationId;
            Position = position;
            PreInitializers = preInitializers;
            PostInitializers = postInitializers;
        }
    }

    public readonly struct DespawnEntityRequest : IGlobalEvent
    {
        public readonly Entity Entity;
        public DespawnEntityRequest(Entity entity)
        {
            Entity = entity;
        }
    }

    public readonly struct EntitySpawnedEvent : IGlobalEvent
    {
        public readonly Entity Entity;

        public EntitySpawnedEvent(Entity entity)
        {
            Entity = entity;
        }
    }

    public readonly struct EntityDespawningEvent : IGlobalEvent
    {
        public readonly Entity Entity;

        public EntityDespawningEvent(Entity entity)
        {
            Entity = entity;
        }
    }

    /// <summary>Runs before the entity is initialized and added to the repository.</summary>
    public interface IEntityPreInitializer
    {
        void PreInitialize(Entity entity);
    }

    /// <summary>Runs after the entity is added to the repository, before it is marked as created.</summary>
    public interface IEntityPostInitializer
    {
        void PostInitialize(Entity entity);
    }

    public class OriginEntityPreInitializer : IEntityPreInitializer
    {
        private readonly string _originId;
        private readonly OriginType _originType;
        private readonly int _spawnSlot;

        public OriginEntityPreInitializer(string originId, OriginType originType, int spawnSlot = -1)
        {
            _originId = originId;
            _originType = originType;
            _spawnSlot = spawnSlot;
        }

        public void PreInitialize(Entity entity)
        {
            entity.AddModule(new OriginModule(_originId, _originType, _spawnSlot));
        }
    }

    public class LootItemEntityPreInitializer : IEntityPreInitializer
    {
        private readonly ItemDefinition _itemDefinition;
        private readonly int _amount;
        private readonly IItemInstanceData _instanceData;

        public LootItemEntityPreInitializer(ItemDefinition itemDefinition, int amount, IItemInstanceData instanceData = null)
        {
            _itemDefinition = itemDefinition;
            _amount = amount;
            _instanceData = instanceData;
        }

        public void PreInitialize(Entity entity)
        {
            entity.AddModule(new LootItemModule(_itemDefinition, _amount, _instanceData));
        }
    }

    public class PlayerEntityPostInitializer : IEntityPostInitializer
    {
        private readonly PlayerContext _playerContext;

        public PlayerEntityPostInitializer(PlayerContext playerContext)
        {
            _playerContext = playerContext;
        }

        public void PostInitialize(Entity entity)
        {
            _playerContext.SetPlayer(entity);

            if (entity.TryGetModule<ControlModule>(out var controlModule))
            {
                foreach (var provider in controlModule.Providers)
                {
                    if (provider is AiControlProvider aiControlProvider)
                    {
                        aiControlProvider.SetEnabled(false);
                    }
                }
            }
        }
    }
}
