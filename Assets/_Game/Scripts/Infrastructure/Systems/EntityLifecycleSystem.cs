using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Shared;
using System;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets._Game.Scripts.Infrastructure.Systems
{
    public sealed class EntityLifecycleSystem : EntitySystemBase, ITickSystem
    {
        private readonly EntityFactory _entityFactory;
        private readonly IEntityViewSpawner _entityViewSpawner;
        private readonly WorldLocationService _locationService;

        protected override EntityQuery EntityQuery { get; } = new(RestrictionState.Disabled, new[] { typeof(DespawnModule) });

        public EntityLifecycleSystem(
            IGlobalEventBus globalEventBus,
            EntityRepository repository,
            EntityFactory entityFactory,
            IEntityViewSpawner entityViewSpawner,
            WorldLocationService locationService) : base(globalEventBus, repository)
        {
            _entityFactory = entityFactory;
            _entityViewSpawner = entityViewSpawner;
            _locationService = locationService;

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

            // 4) Add the entity to the world in its location, loading the location first when needed
            var locationDefinition = request.Placement.Location;
            if (_locationService.TryGetLoaded(locationDefinition.Id, out var location))
            {
                AddToWorld(entity, location, request);
            }
            else
            {
                _ = AddToWorldAfterLoadAsync(entity, request);
            }
        }

        private async Task AddToWorldAfterLoadAsync(Entity entity, SpawnEntityRequest request)
        {
            var locationDefinition = request.Placement.Location;
            LocationInstance location;
            try
            {
                location = await _locationService.EnsureLoadedAsync(locationDefinition);
            }
            catch (Exception exception)
            {
                SLog.Error($"Entity '{request.EntityDefinition.name}' is not spawned because location '{locationDefinition.name}' failed to load: {exception.Message}");
                entity.Dispose();
                return;
            }

            if (!_locationService.TryGetLoaded(locationDefinition.Id, out var loadedLocation) || loadedLocation != location)
            {
                SLog.Error($"Entity '{request.EntityDefinition.name}' is not spawned because location '{locationDefinition.name}' unloaded before the entity was added to it.");
                entity.Dispose();
                return;
            }

            try
            {
                AddToWorld(entity, location, request);
            }
            catch (Exception exception)
            {
                SLog.Exception(exception);
            }
        }

        private void AddToWorld(Entity entity, LocationInstance location, SpawnEntityRequest request)
        {
            // 5) Add entity to repository so it can be found by other systems and modules
            EntityRepository.Add(entity);

            // 6) Apply post-add initialization logic (the entity is already observable through the repository)
            if (request.PostInitializers != null)
            {
                for (int i = 0; i < request.PostInitializers.Length; i++)
                {
                    request.PostInitializers[i].PostInitialize(entity);
                }
            }

            entity.MarkCreated();

            // 7) Put the entity into its location; the view below spawns at the placed position
            _locationService.PlaceEntity(entity, location, request.Placement);

            // 8) Spawn view for the entity
            _entityViewSpawner.SpawnEntityView(entity);

            // 9) Publish entity spawned event
            GlobalEventBus.Publish(new EntitySpawnedEvent(entity));
        }

        private void OnEntityDespawnRequested(DespawnEntityRequest request)
        {
            GlobalEventBus.Publish(new EntityDespawningEvent(request.Entity));

            var stateModule = request.Entity.GetModule<RestrictionStateModule>();
            stateModule.Add(RestrictionState.Disabled);

            _entityViewSpawner.DespawnEntityView(request.Entity);
            EntityRepository.Remove(request.Entity.Id);
        }
    }

    public readonly struct SpawnEntityRequest : IGlobalEvent
    {
        public readonly EntityDefinition EntityDefinition;
        public readonly LocationPlacement Placement;
        public readonly IEntityPreInitializer[] PreInitializers;
        public readonly IEntityPostInitializer[] PostInitializers;

        public SpawnEntityRequest(
            EntityDefinition entityDefinition,
            LocationPlacement placement,
            IEntityPreInitializer[] preInitializers = null,
            IEntityPostInitializer[] postInitializers = null)
        {
            EntityDefinition = entityDefinition;
            Placement = placement;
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

    /// <summary>Gives the entity its own save record when its definition makes it persistent.</summary>
    public sealed class PersistenceKeyEntityPreInitializer : IEntityPreInitializer
    {
        private readonly string _persistenceKey;

        public PersistenceKeyEntityPreInitializer(string persistenceKey)
        {
            _persistenceKey = persistenceKey;
        }

        public void PreInitialize(Entity entity)
        {
            if (entity.TryGetModule<PersistenceModule>(out var persistenceModule))
            {
                persistenceModule.SetKeyIfMissing(_persistenceKey);
            }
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
