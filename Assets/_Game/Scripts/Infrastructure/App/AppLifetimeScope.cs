using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Persistence;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Assets._Game.Scripts.Infrastructure.App
{
    /// <summary>
    /// Root scope of the whole application, created by VContainer from <c>VContainerSettings</c>.
    /// It outlives scene changes and is the parent of every scene scope.
    /// </summary>
    public sealed class AppLifetimeScope : LifetimeScope
    {
        [SerializeField]
        private SaveSlotsConfig _saveSlotsConfig;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<AppBootstrap>();
            builder.Register<SceneFlowService>(Lifetime.Singleton);

            RegisterPersistence(builder);
        }

        private void RegisterPersistence(IContainerBuilder builder)
        {
            builder.RegisterInstance(_saveSlotsConfig);

            builder.Register<ISaveStorage, PlayerPrefsSavesStorage>(Lifetime.Singleton);
            builder.Register<ISaveSerializer, JsonSaveSerializer>(Lifetime.Singleton);
            builder.Register<SaveRepository>(Lifetime.Singleton);

            builder.Register<SaveSlotService>(Lifetime.Singleton);
            builder.Register<AppSettingsService>(Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
