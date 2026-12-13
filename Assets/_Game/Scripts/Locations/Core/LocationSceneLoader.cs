using Assets._Game.Scripts.Shared.Extensions;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Assets._Game.Scripts.Locations.Core
{
    /// <summary>
    /// Loads a location scene additively, shifts its content to the slot origin and builds its scope.
    /// </summary>
    public sealed class LocationSceneLoader : ILocationSceneLoader
    {
        private readonly Dictionary<LocationInstance, Scene> _scenes = new();

        public async Task<LocationInstance> LoadAsync(LocationDefinition definition, int slot, Vector2 origin)
        {
            var operation = SceneManager.LoadSceneAsync(definition.SceneName, LoadSceneMode.Additive);
            if (operation == null)
            {
                throw new InvalidOperationException($"Scene '{definition.SceneName}' of location '{definition.name}' cannot be loaded.");
            }
            await operation.AsTask();

            var scene = SceneManager.GetSceneByName(definition.SceneName);
            try
            {
                if (!scene.IsValid() || !scene.isLoaded)
                {
                    throw new InvalidOperationException($"Scene '{definition.SceneName}' of location '{definition.name}' is not loaded after its load finished.");
                }

                var roots = scene.GetRootGameObjects();
                var offset = (Vector3)origin;
                foreach (var root in roots)
                {
                    root.transform.position += offset;
                }
                Physics2D.SyncTransforms();

                var scope = FindScope(roots, definition);
                var cameraBorder = scope.BordersContext != null ? scope.BordersContext.CameraBorder : null;
                var location = new LocationInstance(definition, slot, origin, scope.MarkersContext.GetEntrancePoints(origin), cameraBorder);
                scope.Build(location);

                _scenes[location] = scene;
                return location;
            }
            catch
            {
                if (scene.IsValid() && scene.isLoaded)
                {
                    _ = SceneManager.UnloadSceneAsync(scene);
                }
                throw;
            }
        }

        public async Task UnloadAsync(LocationInstance location)
        {
            if (!_scenes.Remove(location, out var scene))
            {
                throw new InvalidOperationException($"Location '{location.Definition.name}' in slot {location.Slot} was not loaded by this loader.");
            }

            var operation = SceneManager.UnloadSceneAsync(scene);
            if (operation == null)
            {
                throw new InvalidOperationException($"Scene '{scene.name}' of location '{location.Definition.name}' cannot be unloaded.");
            }
            await operation.AsTask();
        }

        private static LocationLifetimeScope FindScope(GameObject[] roots, LocationDefinition definition)
        {
            LocationLifetimeScope scope = null;
            var scopeCount = 0;
            foreach (var root in roots)
            {
                foreach (var rootScope in root.GetComponentsInChildren<LocationLifetimeScope>(true))
                {
                    scope = rootScope;
                    scopeCount++;
                }
            }

            if (scopeCount != 1)
            {
                throw new InvalidOperationException($"Scene '{definition.SceneName}' of location '{definition.name}' has {scopeCount} location scopes; exactly one is required.");
            }
            if (scope.Definition == null || scope.Definition.Id != definition.Id)
            {
                var sceneLocationName = scope.Definition != null ? scope.Definition.name : "none";
                throw new InvalidOperationException($"Scene '{definition.SceneName}' belongs to location '{sceneLocationName}', not to location '{definition.name}'.");
            }
            if (scope.MarkersContext == null)
            {
                throw new InvalidOperationException($"Scene '{definition.SceneName}' of location '{definition.name}' has no markers context.");
            }
            return scope;
        }
    }
}
