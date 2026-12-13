using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Locations;
using Assets._Game.Tests.EditMode.Items;
using System;
using System.Collections.Generic;
using System.Threading;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Assets._Game.Tests.EditMode.Locations
{
    /// <summary>
    /// Location service over a fake scene loader, with helpers for definitions and entities.
    /// Clears the synchronization context while alive, so code awaiting a load resumes inside the call
    /// that completes it and tests can assert right after.
    /// </summary>
    public sealed class LocationTestContext : IDisposable
    {
        public const float UnloadDelay = 10f;
        public const float LocationSpacing = 1000f;

        private readonly List<Object> _createdObjects = new();
        private readonly SynchronizationContext _previousContext;

        public GlobalEventBus Bus { get; }
        public EntityRepository Entities { get; }
        public LocationConfig Config { get; }
        public FakeLocationSceneLoader Loader { get; }
        public WorldLocationService Service { get; }
        public LocationTransitionSystem Transitions { get; }

        public LocationTestContext()
        {
            _previousContext = SynchronizationContext.Current;
            SynchronizationContext.SetSynchronizationContext(null);

            Bus = new GlobalEventBus();
            Entities = new EntityRepository();
            Config = CreateObject<LocationConfig>();
            ItemTestContext.SetAutoProperty(Config, nameof(LocationConfig.UnloadDelay), UnloadDelay);
            ItemTestContext.SetAutoProperty(Config, nameof(LocationConfig.LocationSpacing), LocationSpacing);
            Loader = new FakeLocationSceneLoader();
            Service = new WorldLocationService(Bus, Entities, Loader, Config);
            Transitions = new LocationTransitionSystem(Bus, Entities, Service);
        }

        public T CreateObject<T>() where T : ScriptableObject
        {
            var createdObject = ScriptableObject.CreateInstance<T>();
            _createdObjects.Add(createdObject);
            return createdObject;
        }

        public LocationDefinition CreateLocation(string name, LocationTransitionDefinition reviveTransition = null)
        {
            var location = CreateObject<LocationDefinition>();
            location.name = name;
            ItemTestContext.SetAutoProperty(location, nameof(LocationDefinition.DisplayName), name);
            ItemTestContext.SetAutoProperty(location, nameof(LocationDefinition.SceneName), name);
            ItemTestContext.SetAutoProperty(location, nameof(LocationDefinition.ReviveLocationTransitionDefinition), reviveTransition);
            return location;
        }

        public LocationEntranceDefinition CreateEntrance(string name)
        {
            var entrance = CreateObject<LocationEntranceDefinition>();
            entrance.name = name;
            return entrance;
        }

        public LocationTransitionDefinition CreateTransition(LocationDefinition location, LocationEntranceDefinition entrance = null)
        {
            var transition = CreateObject<LocationTransitionDefinition>();
            ItemTestContext.SetAutoProperty(transition, nameof(LocationTransitionDefinition.TransitionData), new LocationTransitionData(location, entrance));
            return transition;
        }

        public Entity CreateEntity(OriginType originType)
        {
            var entity = new Entity(null);
            entity.AddModule(new LocationModule());
            entity.AddModule(new SpatialModule());
            entity.AddModule(new OriginModule(string.Empty, originType));
            Entities.Add(entity);
            entity.MarkCreated();
            return entity;
        }

        public Entity CreateEntityIn(LocationInstance location, OriginType originType)
        {
            var entity = CreateEntity(originType);
            Service.PlaceEntity(entity, location, new LocationPlacement(location.Definition));
            return entity;
        }

        /// <summary>Loads a location whose load is not held.</summary>
        public LocationInstance Load(LocationDefinition location)
        {
            return Service.EnsureLoadedAsync(location).Result;
        }

        public void Dispose()
        {
            Transitions.Dispose();
            Service.Dispose();
            Loader.Dispose();
            SynchronizationContext.SetSynchronizationContext(_previousContext);
            foreach (var createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }
            _createdObjects.Clear();
        }
    }
}
