using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.UI.Systems;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using static Assets._Game.Scripts.Locations.LocationTransitionRequirementsData;

namespace Assets._Game.Tests.EditMode.Locations
{
    public sealed class LocationTransitionSystemTests
    {
        private ItemTestContext _items;
        private LocationTestContext _context;
        private ExperienceTable _experienceTable;
        private LocationDefinition _location;
        private ItemDefinition _key;
        private LocationTransitionSystem _system;
        private List<PlayerPromptRequest> _prompts;
        private List<ItemCommandRequest> _itemCommands;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestContext();
            _key = _items.CreateItem("Key", 10);
            _experienceTable = ScriptableObject.CreateInstance<ExperienceTable>();
            ItemTestContext.SetAutoProperty(_experienceTable, nameof(ExperienceTable.ExperienceToLevelUp), new long[] { 0, 100, 200, 300 });
            _context = new LocationTestContext();
            _location = _context.CreateLocation("Dark Forest");

            _system = new LocationTransitionSystem(_context.Bus, _context.Entities, _context.Service);
            _prompts = new List<PlayerPromptRequest>();
            _itemCommands = new List<ItemCommandRequest>();
            _context.Bus.Subscribe<PlayerPromptRequest>(_prompts.Add);
            _context.Bus.Subscribe<ItemCommandRequest>(_itemCommands.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            _context.Dispose();
            _items.Dispose();
            Object.DestroyImmediate(_experienceTable);
        }

        [Test]
        public void ShowPrompt_NoRequirements_ShowsEnterButton()
        {
            var player = CreatePlayer(1, 0);

            _context.Bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(0)));

            Assert.AreEqual(1, _prompts.Count);
            Assert.IsTrue(_prompts[0].ShowButton);
            StringAssert.Contains("Dark Forest", _prompts[0].PromptText);
        }

        [TestCase(2, 3, false)]
        [TestCase(3, 3, true)]
        [TestCase(4, 3, true)]
        public void ShowPrompt_LevelRequirement_ShowsButtonOnlyWhenLevelIsEnough(int playerLevel, int requiredLevel, bool expectedButton)
        {
            var player = CreatePlayer(playerLevel, 0);

            _context.Bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(requiredLevel)));

            Assert.AreEqual(expectedButton, _prompts[0].ShowButton);
            StringAssert.Contains($"Lv. {requiredLevel}+", _prompts[0].PromptText);
        }

        [Test]
        public void ShowPrompt_EntityWithoutLeveling_IgnoresLevelRequirement()
        {
            var entity = new Entity(null);
            _context.Entities.Add(entity);

            _context.Bus.Publish(new LocationTransitionPromptShowRequest(entity.Id, Transition(5)));

            Assert.IsTrue(_prompts[0].ShowButton);
        }

        [TestCase(1, 2, false)]
        [TestCase(2, 2, true)]
        public void ShowPrompt_ItemRequirement_ShowsButtonOnlyWhenItemsAreEnough(int ownedKeys, int requiredKeys, bool expectedButton)
        {
            var player = CreatePlayer(1, ownedKeys);

            _context.Bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(0, Require(_key, requiredKeys))));

            Assert.AreEqual(expectedButton, _prompts[0].ShowButton);
            StringAssert.Contains($"Consumes: Key ({requiredKeys})", _prompts[0].PromptText);
        }

        [Test]
        public void ShowPrompt_EntityWithoutInventory_IgnoresItemRequirement()
        {
            var entity = new Entity(null);
            _context.Entities.Add(entity);

            _context.Bus.Publish(new LocationTransitionPromptShowRequest(entity.Id, Transition(0, Require(_key, 1))));

            Assert.IsTrue(_prompts[0].ShowButton);
        }

        [Test]
        public void HidePrompt_Requested_PublishesHideRequest()
        {
            var player = CreatePlayer(1, 0);

            _context.Bus.Publish(new LocationTransitionPromptHideRequest(player.Id, Transition(0)));

            Assert.AreEqual(1, _prompts.Count);
            Assert.IsFalse(_prompts[0].ShowPrompt);
        }

        [Test]
        public void ShowPrompt_EnterPressed_RequestsTransition()
        {
            var player = CreatePlayer(1, 0);
            var transitions = new List<LocationTransitionRequest>();
            _context.Bus.Subscribe<LocationTransitionRequest>(transitions.Add);
            _context.Bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(0)));

            _prompts[0].Callback();

            Assert.AreEqual(1, transitions.Count);
            Assert.AreEqual(player.Id, transitions[0].EntityId);
        }

        [Test]
        public void Transition_RequirementsNotMet_ConsumesNothing()
        {
            var player = CreatePlayer(1, 1);

            LogAssert.Expect(LogType.Warning, new Regex("does not meet the requirements"));
            _context.Bus.Publish(new LocationTransitionRequest(player.Id, Transition(0, Require(_key, 2))));

            Assert.AreEqual(0, _itemCommands.Count);
            Assert.IsNull(player.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Transition_LocationFailsToLoad_KeepsItemsAndLocation()
        {
            var player = CreatePlayer(1, 2);
            _context.Loader.FailingLocations.Add(_location);

            LogAssert.Expect(LogType.Error, new Regex("could not move to location"));
            _context.Bus.Publish(new LocationTransitionRequest(player.Id, Transition(0, Require(_key, 2))));

            Assert.AreEqual(0, _itemCommands.Count);
            Assert.IsNull(player.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void ShowPrompt_SameItemRequiredTwice_ChecksTotalAmount()
        {
            var player = CreatePlayer(1, 1);

            _context.Bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(0, Require(_key, 1), Require(_key, 1))));

            Assert.IsFalse(_prompts[0].ShowButton);
        }

        [Test]
        public void Transition_RequirementsMet_ConsumesItemsOnlyAfterArrival()
        {
            var player = CreatePlayer(1, 2);
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new LocationTransitionRequest(player.Id, Transition(0, Require(_key, 2))));
            var commandsWhileLoading = _itemCommands.Count;
            _context.Loader.CompleteLoad(_location);

            Assert.AreEqual(0, commandsWhileLoading);
            Assert.AreEqual(1, _itemCommands.Count);
            AssertDestroysKeys(_itemCommands[0], 2);
            Assert.AreEqual(_location.Id, player.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Transition_SameItemRequiredTwice_ConsumesTotalInOneCommand()
        {
            var player = CreatePlayer(1, 2);

            _context.Bus.Publish(new LocationTransitionRequest(player.Id, Transition(0, Require(_key, 1), Require(_key, 1))));

            Assert.AreEqual(1, _itemCommands.Count);
            AssertDestroysKeys(_itemCommands[0], 2);
        }

        [Test]
        public void ShowPrompt_SameItemRequiredTwice_ShowsTotal()
        {
            var player = CreatePlayer(1, 2);

            _context.Bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(0, Require(_key, 1), Require(_key, 1))));

            Assert.IsTrue(_prompts[0].ShowButton);
            StringAssert.Contains("Consumes: Key (2)", _prompts[0].PromptText);
        }

        [Test]
        public void Transition_SecondRequestWhileMoving_ConsumesItemsOnce()
        {
            var player = CreatePlayer(1, 2);
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new LocationTransitionRequest(player.Id, Transition(0, Require(_key, 1))));
            LogAssert.Expect(LogType.Warning, new Regex("is already transitioning"));
            _context.Bus.Publish(new LocationTransitionRequest(player.Id, Transition(0, Require(_key, 1))));
            _context.Loader.CompleteLoad(_location);

            Assert.AreEqual(1, _itemCommands.Count);
            AssertDestroysKeys(_itemCommands[0], 1);
        }

        [Test]
        public void Transition_ItemsGoneWhileLoading_StaysAndConsumesNothing()
        {
            var player = CreatePlayer(1, 1);
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new LocationTransitionRequest(player.Id, Transition(0, Require(_key, 1))));
            player.GetModule<InventoryModule>().Inventory.Remove(new ItemKey(_key.Id), 1);
            LogAssert.Expect(LogType.Warning, new Regex("does not meet the requirements"));
            _context.Loader.CompleteLoad(_location);

            Assert.AreEqual(0, _itemCommands.Count);
            Assert.IsNull(player.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Transition_SameLocation_PlacesAtEntranceAndConsumesItems()
        {
            var player = CreatePlayer(1, 1);
            var location = _context.Load(_location);
            _context.Service.PlaceEntity(player, location, new LocationPlacement(_location, null, new Vector2(3f, 4f)));
            var events = new List<EntityLocationChangedEvent>();
            _context.Bus.Subscribe<EntityLocationChangedEvent>(events.Add);

            _context.Bus.Publish(new LocationTransitionRequest(player.Id, Transition(0, Require(_key, 1))));

            Assert.AreEqual(Vector2.zero, player.GetModule<SpatialModule>().Position);
            Assert.AreEqual(1, events.Count);
            Assert.AreEqual(_location.Id, events[0].FromLocationId);
            Assert.AreEqual(_location.Id, events[0].ToLocationId);
            Assert.AreEqual(1, _itemCommands.Count);
            AssertDestroysKeys(_itemCommands[0], 1);
        }

        [Test]
        public void Transition_BoundEntity_LogsErrorAndConsumesNothing()
        {
            var entity = CreatePlayer(1, 1, OriginType.SpawnSpot);

            LogAssert.Expect(LogType.Error, new Regex("could not move to location"));
            _context.Bus.Publish(new LocationTransitionRequest(entity.Id, Transition(0, Require(_key, 1))));

            Assert.AreEqual(0, _itemCommands.Count);
            Assert.IsNull(entity.GetModule<LocationModule>().CurrentLocationId);
        }

        private Entity CreatePlayer(int level, int keys, OriginType originType = OriginType.Root)
        {
            var inventory = _items.CreateInventory(10);
            if (keys > 0)
            {
                inventory.Add(ItemTestContext.CreateSnapshot(_key, keys));
            }

            var player = _context.CreateEntity(originType);
            player.AddModule(new LevelingModule(level, _experienceTable));
            player.AddModule(new InventoryModule(inventory));
            return player;
        }

        private void AssertDestroysKeys(ItemCommandRequest request, int amount)
        {
            var command = (DestroyItemCommand)request.Command;
            Assert.AreEqual(_key.Id, command.ItemId);
            Assert.AreEqual(amount, command.Amount);
        }

        private LocationTransitionData Transition(int level, params ItemRequirementData[] items)
        {
            var requirements = new LocationTransitionRequirementsData { Level = level, Items = items.Length > 0 ? items : null };
            return new LocationTransitionData(_location, null, requirements);
        }

        private static ItemRequirementData Require(ItemDefinition definition, int amount)
        {
            return new ItemRequirementData { Definition = definition, Amount = amount };
        }
    }
}
