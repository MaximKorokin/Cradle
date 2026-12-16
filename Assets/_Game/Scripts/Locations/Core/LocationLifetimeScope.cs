using Assets._Game.Scripts.Infrastructure.Systems.Location;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Assets._Game.Scripts.Locations.Core
{
    /// <summary>
    /// Scope of one loaded location scene. Build only after the scene content is shifted to its slot origin.
    /// </summary>
    public sealed class LocationLifetimeScope : LifetimeScope
    {
        [SerializeField]
        private LocationDefinition _locationDefinition;
        [SerializeField]
        private LocationMarkersContext _markersContext;
        [SerializeField]
        private LocationBordersContext _bordersContext;

        private LocationInstance _location;

        public LocationDefinition Definition => _locationDefinition;
        public LocationMarkersContext MarkersContext => _markersContext;
        public LocationBordersContext BordersContext => _bordersContext;

        public void Build(LocationInstance location)
        {
            _location = location;
            Build();
        }

        protected override void Awake()
        {
            autoRun = false;
            base.Awake();
        }

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterEntryPoint<LocationSystemRunner>();

            builder.RegisterInstance(_location);
            builder.RegisterInstance(_locationDefinition);
            builder.RegisterComponent(_markersContext);
            builder.RegisterComponent(_bordersContext);
            builder.RegisterInstance(_markersContext.GetEntitySpawnSpotRuntimes(_location.Origin)).AsImplementedInterfaces();

            builder.Register<LocationRuntimeSystem>(Lifetime.Singleton).AsImplementedInterfaces();
        }
    }
}
