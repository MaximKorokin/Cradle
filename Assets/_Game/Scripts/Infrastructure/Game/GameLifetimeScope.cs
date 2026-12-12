using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Control;
using Assets._Game.Scripts.Entities.Control.AI;
using Assets._Game.Scripts.Entities.Faction;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Entities.StatusEffects;
using Assets._Game.Scripts.Entities.Units;
using Assets._Game.Scripts.Infrastructure.Calculators;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Persistence.Codecs;
using Assets._Game.Scripts.Infrastructure.Pooling;
using Assets._Game.Scripts.Infrastructure.Querying;
using Assets._Game.Scripts.Infrastructure.Services;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Infrastructure.Systems.GameAnalytics;
using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Items.Crafting;
using Assets._Game.Scripts.Items.Equipment;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Items.ItemSets;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Locations.Core;
using Assets._Game.Scripts.Quests;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Assets._Game.Scripts.Infrastructure.Game
{
    public class GameLifetimeScope : LifetimeScope
    {
        [SerializeField]
        private ConfigReferences _configReferences;
        [SerializeField]
        private FactionRelations _factionRelations;
        [SerializeField]
        private DefaultPrefabReferences _defaultPrefabReferences;
        [SerializeField]
        private DefaultEntityDefinitionReferences _defaultEntityDefinitionReferences;
        [Space]
        [SerializeField]
        private Camera _mainCamera;
        [SerializeField]
        private CinemachineCameraService _cinemachineCameraService;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<GameBootstrap>();

            builder.RegisterComponentInHierarchy<AppLifecycleBridge>();
            builder.Register<IAppLifecycleHandler, AppLifecycleHandler>(Lifetime.Transient);
            builder.Register<IGlobalEventBus, GlobalEventBus>(Lifetime.Singleton);

            builder.Register<PoolService>(Lifetime.Singleton);
            builder.RegisterInstance(_defaultPrefabReferences);
            builder.RegisterInstance(_defaultEntityDefinitionReferences);

            builder.RegisterComponent(_mainCamera);
            builder.RegisterComponent(_cinemachineCameraService).AsImplementedInterfaces().AsSelf();

            builder.Register<DispatcherService>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<UnityWorldQuery>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<EntitySensor>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<PlayerControlProvider>(Lifetime.Singleton);
            builder.Register<PlayerContext>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<LocationManager>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<WorldLocationService>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<LocationSceneLoader>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<LocationCatalog>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<LocationEntranceCatalog>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<QuestDefinitionCatalog>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            RegisterConfigs(builder);
            RegisterSystems(builder);
            RegisterSavesFeature(builder);
            RegisterEntityFeature(builder);
            RegisterEntityModuleFactories(builder);
            RegisterItemFeature(builder);
            RegisterCraftingFeature(builder);

            RegisterCalculators(builder);
        }

        private void RegisterConfigs(IContainerBuilder builder)
        {
            builder.RegisterInstance(_configReferences.NewGameConfig);

            builder.RegisterInstance(_configReferences.StatusEffectsConfig);
            builder.RegisterInstance(_configReferences.ItemsConfig);
            builder.RegisterInstance(_configReferences.EntityUnitConfig);
            builder.RegisterInstance(_configReferences.StatsConfig);
            builder.RegisterInstance(_configReferences.SaveConfig);
            builder.RegisterInstance(_configReferences.DespawnConfig);
            builder.RegisterInstance(_configReferences.LevelingConfig);
            builder.RegisterInstance(_configReferences.LootConfig);
            builder.RegisterInstance(_configReferences.LocationConfig);
            builder.RegisterInstance(_configReferences.FloatingTextConfig);
            builder.RegisterInstance(_configReferences.ReviveConfig);
            builder.RegisterInstance(_configReferences.MoveTargetIndicatorConfig);
            builder.RegisterInstance(_configReferences.UITooltipConfig);
            builder.RegisterInstance(_configReferences.UIWindowsConfig);
            builder.RegisterInstance(_configReferences.GameAnalyticsConfig);
        }

        private void RegisterSystems(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<SystemRunner>();

            builder.Register<GameInputSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<PersistenceSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<LocomotionSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<AppearanceSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<StatSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ActionSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ControlSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<PlayerControlSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<StatusEffectSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<KillRewardSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<LootSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<EntityLifecycleSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<LevelingSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<AttackModifierSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<EquipmentSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ItemSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<InteractionSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<EntityPlacementSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<LocationTransitionSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<CameraFollowSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<FloatingTextSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<EntityReviveSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<PlayerRevivePromptSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<CraftingSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<QuestSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<ResetSystem>(Lifetime.Singleton).AsImplementedInterfaces();

            builder.Register<GameAnalyticsSystem>(Lifetime.Singleton).AsImplementedInterfaces();
            builder.Register<GameLoggingService>(Lifetime.Singleton);
            builder.Register<GameStatisticsService>(Lifetime.Singleton);
        }

        private void RegisterSavesFeature(IContainerBuilder builder)
        {
            builder.Register<SaveService>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<GameSaveRepository>(Lifetime.Singleton);
            builder.Register<ISaveStorage, PlayerPrefsSavesStorage>(Lifetime.Singleton);
            builder.Register<ISaveSerializer, JsonSaveSerializer>(Lifetime.Singleton);

            builder.Register<IDataCodec, CooldownDataCodec>(Lifetime.Singleton);
            builder.Register<IDataCodec, EnchantDataCodec>(Lifetime.Singleton);
            builder.Register<IDataCodec, EmptyCodec>(Lifetime.Singleton);

            builder.Register<IDataCodec, QuestObjectiveCodec>(Lifetime.Singleton);

            builder.Register<CodecRegistry>(Lifetime.Singleton);
        }

        private void RegisterEntityFeature(IContainerBuilder builder)
        {
            builder.Register<EntityViewService>(Lifetime.Singleton);

            builder.Register<StatusEffectDefinitionCatalog>(Lifetime.Singleton);

            builder.Register<EntityDefinitionCatalog>(Lifetime.Singleton);
            builder.Register<EntityRepository>(Lifetime.Singleton);
            builder.Register<EntityFactory>(Lifetime.Singleton);

            builder.Register<EntityViewProvider>(Lifetime.Singleton);
            builder.Register<EntityVisualModelCatalog>(Lifetime.Singleton);

            builder.Register<FactionRelationResolver>(Lifetime.Singleton);
            builder.RegisterInstance(_factionRelations);

            builder.Register<ActionEvaluator>(Lifetime.Singleton);
        }

        private void RegisterEntityModuleFactories(IContainerBuilder builder)
        {
            builder.Register<PersistenceModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<StatsControllerAssembler>(Lifetime.Singleton);
            builder.Register<StatModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<AppearanceModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<StorageModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<InventoryModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<EquipmentModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<UnitViewProvider>(Lifetime.Singleton);
            builder.Register<UnitsControllerFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<ControlModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<AiBrainFactory>(Lifetime.Singleton);
            builder.Register<IntentModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<KinematicsModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
            builder.Register<SpatialModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<RestrictionStateModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<FactionModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<ActionModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<KillRewardModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<DespawnModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<WanderModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<LevelingModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<StatusEffectModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<ShopModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<QuestModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<QuestGiverModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<CraftingModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<PlayerPromptBehaviourModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<CreatureModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<HealthModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<LocationModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();

            builder.Register<OriginModuleFactory>(Lifetime.Singleton).AsImplementedInterfaces().AsSelf();
        }

        private void RegisterCalculators(IContainerBuilder builder)
        {
            builder.Register<IDamageCalculator, DamageCalculator>(Lifetime.Singleton);
            builder.Register<DerivedStatsCalculator>(Lifetime.Singleton);
        }

        private void RegisterItemFeature(IContainerBuilder builder)
        {
            builder.Register<ItemInstanceDataFactory>(Lifetime.Singleton);
            builder.Register<ItemStackFactory>(Lifetime.Singleton);
            builder.Register<ItemDefinitionCatalog>(Lifetime.Singleton);
            builder.Register<ItemSetDefinitionCatalog>(Lifetime.Singleton);
            builder.Register<ItemCommandHandler>(Lifetime.Singleton);

            builder.Register<InventoryModelFactory>(Lifetime.Singleton);
            builder.Register<EquipmentModelFactory>(Lifetime.Singleton);

            builder.Register<ItemContainerResolver>(Lifetime.Singleton);
        }

        private void RegisterCraftingFeature(IContainerBuilder builder)
        {
            builder.Register<CraftingRecipeDefinitionCatalog>(Lifetime.Singleton);
            builder.Register<CraftingService>(Lifetime.Singleton);
        }
    }
}
