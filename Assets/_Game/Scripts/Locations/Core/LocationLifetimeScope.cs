using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Shared;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Assets._Game.Scripts.Locations.Core
{
    public class LocationLifetimeScope : LifetimeScope
    {
        [SerializeField]
        private LocationDefinition _locationDefinition;
        [SerializeField]
        private LocationMarkersContext _markersContext;
        [SerializeField]
        private LocationBordersContext _bordersContext;

        protected override void Configure(IContainerBuilder builder)
        {
            UnityEngine.SceneManagement.SceneManager.GetActiveScene();

            builder.RegisterEntryPoint<LocationBootstrap>();
            builder.RegisterEntryPoint<LocationSystemRunner>();

            if (_locationDefinition == null)
            {
                SLog.Error($"LocationDefinition is not assigned in {nameof(LocationLifetimeScope)}.");
                throw new System.InvalidOperationException($"LocationDefinition is not assigned in {nameof(LocationLifetimeScope)}.");
            }
            builder.RegisterInstance(_locationDefinition);

            builder.RegisterComponent(_markersContext);
            builder.RegisterComponent(_bordersContext);

            builder.RegisterInstance(_markersContext.GetEntitySpawnSpotRuntimes(Vector2.zero)).AsImplementedInterfaces();

            builder.Register<LocationRuntimeSystem>(Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
