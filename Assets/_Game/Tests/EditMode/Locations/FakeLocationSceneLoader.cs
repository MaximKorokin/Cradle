using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Locations.Markers;
using Assets._Game.Tests.EditMode.Items;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Assets._Game.Tests.EditMode.Locations
{
    /// <summary>
    /// Scene loader that builds <see cref="LocationInstance"/>s in memory. Loads and unloads finish at once
    /// unless held; a held one finishes when the test completes or fails it.
    /// Entrances are marker objects placed at the location origin plus their local position;
    /// a location without entrances set by the test gets one entrance without a definition at its origin.
    /// Every location gets a box collider of its own as its camera border.
    /// </summary>
    public sealed class FakeLocationSceneLoader : ILocationSceneLoader, IDisposable
    {
        private readonly Dictionary<LocationDefinition, (LocationEntranceDefinition Entrance, Vector2 LocalPosition)[]> _entrances = new();
        private readonly List<GameObject> _sceneObjects = new();
        private readonly Dictionary<LocationDefinition, (TaskCompletionSource<LocationInstance> Completion, LocationInstance Location)> _heldLoads = new();
        private readonly Dictionary<LocationDefinition, TaskCompletionSource<bool>> _heldUnloads = new();

        public bool HoldLoads { get; set; }
        public bool HoldUnloads { get; set; }
        public HashSet<LocationDefinition> FailingLocations { get; } = new();
        public HashSet<LocationDefinition> FailingUnloads { get; } = new();
        public List<(LocationDefinition Definition, int Slot, Vector2 Origin)> LoadCalls { get; } = new();
        public List<LocationInstance> UnloadCalls { get; } = new();

        public static LocationEntranceMarker CreateEntranceMarker(LocationEntranceDefinition entrance, Vector2 worldPosition)
        {
            var markerObject = new GameObject(entrance != null ? entrance.name : "Entrance");
            markerObject.transform.position = worldPosition;
            var marker = markerObject.AddComponent<LocationEntranceMarker>();
            ItemTestContext.SetAutoProperty(marker, nameof(LocationEntranceMarker.LocationEntranceDefinition), entrance);
            return marker;
        }

        public void SetEntrances(LocationDefinition definition, params (LocationEntranceDefinition Entrance, Vector2 LocalPosition)[] entrances)
        {
            _entrances[definition] = entrances;
        }

        public Task<LocationInstance> LoadAsync(LocationDefinition definition, int slot, Vector2 origin)
        {
            LoadCalls.Add((definition, slot, origin));

            if (FailingLocations.Contains(definition))
            {
                return Task.FromException<LocationInstance>(new InvalidOperationException($"Scene of '{definition.name}' failed to load."));
            }

            var cameraBorderObject = new GameObject($"{definition.name} camera border");
            _sceneObjects.Add(cameraBorderObject);
            var location = new LocationInstance(definition, slot, origin, CreateEntranceMarkers(definition, origin), cameraBorderObject.AddComponent<BoxCollider2D>());

            if (!HoldLoads)
            {
                return Task.FromResult(location);
            }

            var completion = new TaskCompletionSource<LocationInstance>();
            _heldLoads[definition] = (completion, location);
            return completion.Task;
        }

        public void CompleteLoad(LocationDefinition definition)
        {
            var heldLoad = _heldLoads[definition];
            _heldLoads.Remove(definition);
            heldLoad.Completion.SetResult(heldLoad.Location);
        }

        public void FailLoad(LocationDefinition definition, Exception exception)
        {
            var heldLoad = _heldLoads[definition];
            _heldLoads.Remove(definition);
            heldLoad.Completion.SetException(exception);
        }

        public Task UnloadAsync(LocationInstance location)
        {
            UnloadCalls.Add(location);

            if (FailingUnloads.Contains(location.Definition))
            {
                return Task.FromException(new InvalidOperationException($"Scene of '{location.Definition.name}' failed to unload."));
            }

            if (!HoldUnloads)
            {
                return Task.CompletedTask;
            }

            var completion = new TaskCompletionSource<bool>();
            _heldUnloads[location.Definition] = completion;
            return completion.Task;
        }

        public void CompleteUnload(LocationDefinition definition)
        {
            var completion = _heldUnloads[definition];
            _heldUnloads.Remove(definition);
            completion.SetResult(true);
        }

        public void Dispose()
        {
            for (int i = 0; i < _sceneObjects.Count; i++)
            {
                Object.DestroyImmediate(_sceneObjects[i]);
            }
            _sceneObjects.Clear();
        }

        private LocationEntranceMarker[] CreateEntranceMarkers(LocationDefinition definition, Vector2 origin)
        {
            if (!_entrances.TryGetValue(definition, out var entrances))
            {
                entrances = new (LocationEntranceDefinition Entrance, Vector2 LocalPosition)[] { (null, Vector2.zero) };
            }

            var markers = new LocationEntranceMarker[entrances.Length];
            for (int i = 0; i < entrances.Length; i++)
            {
                markers[i] = CreateEntranceMarker(entrances[i].Entrance, origin + entrances[i].LocalPosition);
                _sceneObjects.Add(markers[i].gameObject);
            }
            return markers;
        }
    }
}
