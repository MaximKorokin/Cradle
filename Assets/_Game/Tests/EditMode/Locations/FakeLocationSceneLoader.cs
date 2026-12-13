using Assets._Game.Scripts.Locations;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Locations
{
    /// <summary>
    /// Scene loader that builds <see cref="LocationInstance"/>s in memory. Loads and unloads finish at once
    /// unless held; a held one finishes when the test completes or fails it.
    /// A location without entrances set by the test gets one entrance "start" at its origin.
    /// </summary>
    public sealed class FakeLocationSceneLoader : ILocationSceneLoader
    {
        private readonly Dictionary<LocationDefinition, LocationEntrancePoint[]> _entrances = new();
        private readonly Dictionary<LocationDefinition, (TaskCompletionSource<LocationInstance> Completion, LocationInstance Location)> _heldLoads = new();
        private readonly Dictionary<LocationDefinition, TaskCompletionSource<bool>> _heldUnloads = new();

        public bool HoldLoads { get; set; }
        public bool HoldUnloads { get; set; }
        public HashSet<LocationDefinition> FailingLocations { get; } = new();
        public HashSet<LocationDefinition> FailingUnloads { get; } = new();
        public List<(LocationDefinition Definition, int Slot, Vector2 Origin)> LoadCalls { get; } = new();
        public List<LocationInstance> UnloadCalls { get; } = new();

        public void SetEntrances(LocationDefinition definition, params LocationEntrancePoint[] entrances)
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

            var entrances = _entrances.TryGetValue(definition, out var definedEntrances)
                ? definedEntrances
                : new[] { new LocationEntrancePoint("start", Vector2.zero) };
            var location = new LocationInstance(definition, slot, origin, entrances, null);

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
    }
}
