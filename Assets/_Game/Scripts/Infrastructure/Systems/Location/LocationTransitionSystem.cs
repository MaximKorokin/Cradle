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

            Move(new MoveEntityRequest(
                entity,
                LocationPlacement.FromTransition(transitionData),
                () => MeetsRequirementsOnArrival(entity, transitionData, itemTotals),
                moved =>
                {
                    if (moved)
                    {
                        ConsumeItems(entity, itemTotals);
                    }
                }));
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

        private void OnMoveEntityRequested(MoveEntityRequest request)
        {
            Move(request);
        }

        /// <summary>
        /// Places the entity at once when the destination is loaded, otherwise after the destination loads.
        /// An entity that is not created yet is being spawned, so it may be bound to its location.
        /// </summary>
        private void Move(MoveEntityRequest request)
        {
            var entity = request.Entity;
            var locationDefinition = request.Placement.Location;
            if (entity.IsCreated && entity.IsBoundToLocation())
            {
                SLog.Error($"Entity '{entity.Id}' is bound to its location and cannot move to location '{locationDefinition.name}'.");
                Complete(request, false);
                return;
            }
            if (_movingEntities.Contains(entity))
            {
                SLog.Warn($"Entity '{entity.Id}' is already moving to a location; ignoring the move to location '{locationDefinition.name}'.");
                Complete(request, false);
                return;
            }

            if (_locationService.TryGetLoaded(locationDefinition.Id, out var location))
            {
                Arrive(request, location);
                return;
            }
            _ = MoveAfterLoadAsync(request);
        }

        private async Task MoveAfterLoadAsync(MoveEntityRequest request)
        {
            var entity = request.Entity;
            var locationDefinition = request.Placement.Location;
            LocationInstance location = null;
            _movingEntities.Add(entity);
            try
            {
                location = await _locationService.EnsureLoadedAsync(locationDefinition);
            }
            catch (Exception exception)
            {
                SLog.Error($"Entity '{entity.Id}' cannot move to location '{locationDefinition.name}' because the location failed to load: {exception}");
            }
            finally
            {
                _movingEntities.Remove(entity);
            }

            if (location == null || (entity.IsCreated && !_entityRepository.Contains(entity.Id)))
            {
                Complete(request, false);
                return;
            }
            if (!_locationService.IsLoaded(location))
            {
                SLog.Error($"Entity '{entity.Id}' cannot move to location '{locationDefinition.name}' because the location unloaded right after it loaded.");
                Complete(request, false);
                return;
            }

            Arrive(request, location);
        }

        /// <summary>
        /// Only an entity that was created before it arrives has a view to reposition.
        /// An exception is logged and the move still gets its answer: true only when placing has started
        /// and the entity is in the destination.
        /// </summary>
        private void Arrive(MoveEntityRequest request, LocationInstance location)
        {
            var entity = request.Entity;
            var wasCreated = entity.IsCreated;
            var isPlacing = false;
            try
            {
                if (request.PrepareArrival != null && !request.PrepareArrival())
                {
                    Complete(request, false);
                    return;
                }

                isPlacing = true;
                _locationService.PlaceEntity(entity, location, request.Placement);
                if (wasCreated && entity.TryGetModule<SpatialModule>(out var spatialModule))
                {
                    entity.Publish(new EntityRepositionRequest(spatialModule.Position));
                }
            }
            catch (Exception exception)
            {
                SLog.Exception(exception);
            }

            var isInDestination = isPlacing
                && entity.TryGetModule<LocationModule>(out var locationModule)
                && locationModule.CurrentLocationId == location.Definition.Id;
            Complete(request, isInDestination);
        }

        private static void Complete(MoveEntityRequest request, bool moved)
        {
            if (request.OnCompleted == null)
            {
                return;
            }

            try
            {
                request.OnCompleted(moved);
            }
            catch (Exception exception)
            {
                SLog.Exception(exception);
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
        /// <summary>Called right before the entity is placed, when its destination is loaded. Returning false cancels the move.</summary>
        public readonly Func<bool> PrepareArrival;
        /// <summary>
        /// Called once, with true when the entity arrives and with false when it stays where it was.
        /// A refused move or a move to a loaded destination answers inside the publish call,
        /// any other move answers after the destination loads.
        /// </summary>
        public readonly Action<bool> OnCompleted;

        public MoveEntityRequest(Entity entity, LocationPlacement placement, Func<bool> prepareArrival = null, Action<bool> onCompleted = null)
        {
            Entity = entity;
            Placement = placement;
            PrepareArrival = prepareArrival;
            OnCompleted = onCompleted;
        }
    }
}
