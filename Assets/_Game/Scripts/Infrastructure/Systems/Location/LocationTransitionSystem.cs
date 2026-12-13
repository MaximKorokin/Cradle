using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Shared;
using Assets._Game.Scripts.Shared.Utils;
using Assets._Game.Scripts.UI.Systems;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace Assets._Game.Scripts.Infrastructure.Systems.Location
{
    public sealed class LocationTransitionSystem : SystemBase
    {
        private readonly EntityRepository _entityRepository;
        private readonly WorldLocationService _locationService;
        private readonly HashSet<string> _transitioningEntityIds = new();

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

        private void OnLocationTransitionRequested(LocationTransitionRequest request)
        {
            _ = HandleTransitionAsync(request);
        }

        private async Task HandleTransitionAsync(LocationTransitionRequest request)
        {
            var entity = _entityRepository.Get(request.EntityId);
            var transitionData = request.LocationTransitionData;
            var location = transitionData.LocationDefinition;
            var itemTotals = GetItemTotals(transitionData.RequirementsData);

            if (!MeetsRequirements(entity, transitionData.RequirementsData.Level, itemTotals))
            {
                SLog.Warn($"Entity '{request.EntityId}' does not meet the requirements to transition to location '{location.Id}'. Doing nothing.");
                return;
            }
            if (!_transitioningEntityIds.Add(entity.Id))
            {
                SLog.Warn($"Entity '{entity.Id}' is already transitioning to a location; ignoring the transition to location '{location.name}'.");
                return;
            }

            try
            {
                await TransitionAsync(entity, transitionData, itemTotals);
            }
            finally
            {
                _transitioningEntityIds.Remove(entity.Id);
            }
        }

        /// <summary>
        /// Checks the requirements when the destination has loaded, because items can leave the inventory while it loads.
        /// Required items are consumed only after the entity arrives, so a failed move costs nothing.
        /// </summary>
        private async Task TransitionAsync(Entity entity, LocationTransitionData transitionData, List<(ItemDefinition Definition, int Amount)> itemTotals)
        {
            var location = transitionData.LocationDefinition;
            try
            {
                await _locationService.EnsureLoadedAsync(location);
                if (!_entityRepository.Contains(entity.Id))
                {
                    return;
                }
                if (!MeetsRequirements(entity, transitionData.RequirementsData.Level, itemTotals))
                {
                    SLog.Warn($"Entity '{entity.Id}' does not meet the requirements to transition to location '{location.Id}' after it loaded. Doing nothing.");
                    return;
                }

                await _locationService.MoveEntityAsync(entity, LocationPlacement.FromTransition(transitionData));
            }
            catch (Exception exception)
            {
                SLog.Error($"Entity '{entity.Id}' could not move to location '{location.name}': {exception.Message}");
                return;
            }

            if (entity.TryGetModule<InventoryModule>(out _))
            {
                for (int i = 0; i < itemTotals.Count; i++)
                {
                    GlobalEventBus.Publish(new ItemCommandRequest(new DestroyItemCommand(ItemContainerPath.Inventory(entity.Id), itemTotals[i].Definition.Id, itemTotals[i].Amount)));
                }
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
}
