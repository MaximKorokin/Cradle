using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Shared;
using Assets._Game.Scripts.Shared.Extensions;
using Assets._Game.Scripts.Shared.Utils;
using Assets._Game.Scripts.UI.Systems;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Assets._Game.Scripts.Infrastructure.Systems.Location
{
    /// <summary>
    /// Moves entities between locations: handles <see cref="MoveEntityRequest"/> and the transitions through gates.
    /// </summary>
    public sealed class LocationTransitionSystem : SystemBase
    {
        private readonly EntityRepository _entityRepository;
        private readonly WorldLocationService _locationService;
        private readonly HashSet<Entity> _movingEntities = new();

        public LocationTransitionSystem(
            IGlobalEventBus globalEventBus,
            EntityRepository entityRepository,
            WorldLocationService locationService) : base(globalEventBus)
        {
            _entityRepository = entityRepository;
            _locationService = locationService;

            TrackGlobalEvent<LocationTransitionPromptShowRequest>(OnLocationTransitionPromptShowRequested);
            TrackGlobalEvent<LocationTransitionPromptHideRequest>(OnLocationTransitionPromptHideRequested);
            TrackGlobalEvent<LocationTransitionRequest>(OnLocationTransitionRequested);
            TrackGlobalEvent<MoveEntityRequest>(OnMoveEntityRequested);
        }

        private void OnLocationTransitionPromptShowRequested(LocationTransitionPromptShowRequest request)
        {
            var entity = _entityRepository.Get(request.EntityId);
            var itemTotals = GetItemTotals(request.LocationTransitionData.RequirementsData);
            if (MeetsRequirements(entity, request.LocationTransitionData.RequirementsData.Level, itemTotals))
            {
                GlobalEventBus.Publish(PlayerPromptRequest.GetShowRequest(
                    GetPromptText(request.LocationTransitionData, itemTotals, true),
                    "Enter",
                    () => GlobalEventBus.Publish(new LocationTransitionRequest(request.EntityId, request.LocationTransitionData))));
            }
            else
            {
                GlobalEventBus.Publish(PlayerPromptRequest.GetShowWithoutButtonRequest(
                    GetPromptText(request.LocationTransitionData, itemTotals, false)));
            }
        }

        private void OnLocationTransitionPromptHideRequested(LocationTransitionPromptHideRequest request)
        {
            GlobalEventBus.Publish(PlayerPromptRequest.GetHideRequest());
        }

        /// <summary>
        /// Checks the requirements again right before the entity arrives, because items can leave the inventory
        /// while the destination loads. Required items are consumed only after the entity arrives, so a failed move costs nothing.
        /// </summary>
        private void OnLocationTransitionRequested(LocationTransitionRequest request)
        {
            var entity = _entityRepository.Get(request.EntityId);
            var transitionData = request.LocationTransitionData;
            var itemTotals = GetItemTotals(transitionData.RequirementsData);

            if (!MeetsRequirements(entity, transitionData.RequirementsData.Level, itemTotals))
            {
                SLog.Warn($"Entity '{request.EntityId}' does not meet the requirements to transition to location '{transitionData.LocationDefinition.Id}'. Doing nothing.");
                return;
            }

            Move(
                entity,
                LocationPlacement.FromTransition(transitionData),
                () => MeetsRequirementsOnArrival(entity, transitionData, itemTotals),
                moved =>
                {
                    if (moved)
                    {
                        ConsumeItems(entity, itemTotals);
                    }
                });
        }

        private void OnMoveEntityRequested(MoveEntityRequest request)
        {
            Move(request.Entity, request.Placement, null, request.OnCompleted);
        }

        /// <summary>
        /// Places the entity at once when the destination is loaded, otherwise after the destination loads.
        /// An entity that is not in the entity repository yet is being spawned: it may be bound to its location,
        /// and it has no view to reposition. <paramref name="canArrive"/> is asked right before the entity is placed.
        /// </summary>
        private void Move(Entity entity, LocationPlacement placement, Func<bool> canArrive, Action<bool> onCompleted)
        {
            var isInWorld = _entityRepository.Contains(entity.Id);
            if (isInWorld && entity.IsBoundToLocation())
            {
                SLog.Error($"Entity '{entity.Id}' is bound to its location and cannot move to location '{placement.Location.name}'.");
                Complete(onCompleted, false);
                return;
            }
            if (_movingEntities.Contains(entity))
            {
                SLog.Warn($"Entity '{entity.Id}' is already moving to a location; ignoring the move to location '{placement.Location.name}'.");
                Complete(onCompleted, false);
                return;
            }

            if (_locationService.TryGetLoaded(placement.Location.Id, out var location))
            {
                Arrive(entity, location, placement, isInWorld, canArrive, onCompleted);
                return;
            }
            _ = MoveAfterLoadAsync(entity, placement, isInWorld, canArrive, onCompleted);
        }

        private async Task MoveAfterLoadAsync(Entity entity, LocationPlacement placement, bool isInWorld, Func<bool> canArrive, Action<bool> onCompleted)
        {
            LocationInstance location;
            _movingEntities.Add(entity);
            try
            {
                location = await _locationService.EnsureLoadedAsync(placement.Location);
            }
            catch (Exception exception)
            {
                _movingEntities.Remove(entity);
                SLog.Error($"Entity '{entity.Id}' cannot move to location '{placement.Location.name}' because the location failed to load: {exception.Message}");
                Complete(onCompleted, false);
                return;
            }
            _movingEntities.Remove(entity);

            if (isInWorld && !_entityRepository.Contains(entity.Id))
            {
                Complete(onCompleted, false);
                return;
            }
            if (!_locationService.TryGetLoaded(placement.Location.Id, out var loadedLocation) || loadedLocation != location)
            {
                SLog.Error($"Entity '{entity.Id}' cannot move to location '{placement.Location.name}' because the location unloaded right after it loaded.");
                Complete(onCompleted, false);
                return;
            }

            Arrive(entity, location, placement, isInWorld, canArrive, onCompleted);
        }

        /// <summary>
        /// An exception is logged and the move still gets its answer: false when the exception
        /// comes before the entity is placed, true once placing has started.
        /// </summary>
        private void Arrive(Entity entity, LocationInstance location, LocationPlacement placement, bool isInWorld, Func<bool> canArrive, Action<bool> onCompleted)
        {
            var isPlacing = false;
            try
            {
                if (canArrive != null && !canArrive())
                {
                    Complete(onCompleted, false);
                    return;
                }

                isPlacing = true;
                _locationService.PlaceEntity(entity, location, placement);
                if (isInWorld && entity.TryGetModule<SpatialModule>(out var spatialModule))
                {
                    entity.Publish(new EntityRepositionRequest(spatialModule.Position));
                }
            }
            catch (Exception exception)
            {
                SLog.Exception(exception);
            }

            Complete(onCompleted, isPlacing);
        }

        private static void Complete(Action<bool> onCompleted, bool moved)
        {
            if (onCompleted == null)
            {
                return;
            }

            try
            {
                onCompleted(moved);
            }
            catch (Exception exception)
            {
                SLog.Exception(exception);
            }
        }

        private static bool MeetsRequirementsOnArrival(Entity entity, LocationTransitionData transitionData, List<(ItemDefinition Definition, int Amount)> itemTotals)
        {
            if (MeetsRequirements(entity, transitionData.RequirementsData.Level, itemTotals))
            {
                return true;
            }

            SLog.Warn($"Entity '{entity.Id}' does not meet the requirements to transition to location '{transitionData.LocationDefinition.Id}' when it arrives. Doing nothing.");
            return false;
        }

        private void ConsumeItems(Entity entity, List<(ItemDefinition Definition, int Amount)> itemTotals)
        {
            if (!entity.TryGetModule<InventoryModule>(out _))
            {
                return;
            }

            for (int i = 0; i < itemTotals.Count; i++)
            {
                GlobalEventBus.Publish(new ItemCommandRequest(new DestroyItemCommand(ItemContainerPath.Inventory(entity.Id), itemTotals[i].Definition.Id, itemTotals[i].Amount)));
            }
        }

        /// <summary>Sums the required amount of each item, in the order the items first appear.</summary>
        private static List<(ItemDefinition Definition, int Amount)> GetItemTotals(LocationTransitionRequirementsData requirementsData)
        {
            var itemTotals = new List<(ItemDefinition Definition, int Amount)>();
            if (requirementsData.Items == null)
            {
                return itemTotals;
            }

            foreach (var item in requirementsData.Items)
            {
                var index = itemTotals.FindIndex(total => total.Definition == item.Definition);
                if (index < 0)
                {
                    itemTotals.Add((item.Definition, item.Amount));
                }
                else
                {
                    itemTotals[index] = (item.Definition, itemTotals[index].Amount + item.Amount);
                }
            }
            return itemTotals;
        }

        private static bool MeetsRequirements(Entity entity, int requiredLevel, List<(ItemDefinition Definition, int Amount)> itemTotals)
        {
            if (entity.TryGetModule<LevelingModule>(out var levelingModule) && levelingModule.Level < requiredLevel)
            {
                return false;
            }
            if (entity.TryGetModule<InventoryModule>(out var inventoryModule))
            {
                foreach (var itemTotal in itemTotals)
                {
                    if (!inventoryModule.Inventory.Has(new ItemKey(itemTotal.Definition.Id), itemTotal.Amount))
                    {
                        return false;
                    }
                }
            }
            return true;
        }

        private static string GetPromptText(LocationTransitionData transitionData, List<(ItemDefinition Definition, int Amount)> itemTotals, bool canEnter)
        {
            var statusText = canEnter ? "Entrance to" : "Cannot enter";
            var requiredItemsText = itemTotals.Count > 0
                ? "Consumes: " + string.Join(", ", itemTotals.Select(i => $"{i.Definition.Name} ({i.Amount})"))
                : string.Empty;
            return $"<size=80%><color=#888888>{statusText}</color></size>{Environment.NewLine}" +
                   $"{transitionData.LocationDefinition.DisplayName} " +
                   $"<size=60%><color=#888888>(Lv. {transitionData.RequirementsData.Level}+)" +
                   $"{(string.IsNullOrWhiteSpace(requiredItemsText) ? string.Empty : Environment.NewLine) + requiredItemsText}</color></size>";
        }
    }

    public readonly struct LocationTransitionPromptShowRequest : IGlobalEvent
    {
        public readonly string EntityId;
        public readonly LocationTransitionData LocationTransitionData;

        public LocationTransitionPromptShowRequest(string entityId, LocationTransitionData locationTransitionData)
        {
            EntityId = entityId;
            LocationTransitionData = locationTransitionData;
        }
    }

    public readonly struct LocationTransitionPromptHideRequest : IGlobalEvent
    {
        public readonly string EntityId;
        public readonly LocationTransitionData LocationTransitionData;

        public LocationTransitionPromptHideRequest(string entityId, LocationTransitionData locationTransitionData)
        {
            EntityId = entityId;
            LocationTransitionData = locationTransitionData;
        }
    }

    public readonly struct LocationTransitionRequest : IGlobalEvent
    {
        public readonly string EntityId;
        public readonly LocationTransitionData LocationTransitionData;

        public LocationTransitionRequest(string entityId, LocationTransitionData locationTransitionData)
        {
            EntityId = entityId;
            LocationTransitionData = locationTransitionData;
        }
    }

    public readonly struct MoveEntityRequest : IGlobalEvent
    {
        public readonly Entity Entity;
        public readonly LocationPlacement Placement;
        /// <summary>
        /// Called once, with true when the entity arrives and with false when it stays where it was.
        /// A refused move or a move to a loaded destination answers inside the publish call,
        /// any other move answers after the destination loads.
        /// </summary>
        public readonly Action<bool> OnCompleted;

        public MoveEntityRequest(Entity entity, LocationPlacement placement, Action<bool> onCompleted = null)
        {
            Entity = entity;
            Placement = placement;
            OnCompleted = onCompleted;
        }
    }
}
