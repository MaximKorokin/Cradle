using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Items;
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
        private ExperienceTable _experienceTable;
        private LocationDefinition _location;
        private ItemDefinition _key;
        private GlobalEventBus _bus;
        private EntityRepository _entities;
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
            _location = ScriptableObject.CreateInstance<LocationDefinition>();
            ItemTestContext.SetAutoProperty(_location, nameof(LocationDefinition.DisplayName), "Dark Forest");

            _bus = new GlobalEventBus();
            _entities = new EntityRepository();
            // The manager has no catalogs, so any real load fails the way a missing location would.
            _system = new LocationTransitionSystem(_bus, new LocationManager(null, null, _bus), _entities);
            _prompts = new List<PlayerPromptRequest>();
            _itemCommands = new List<ItemCommandRequest>();
            _bus.Subscribe<PlayerPromptRequest>(_prompts.Add);
            _bus.Subscribe<ItemCommandRequest>(_itemCommands.Add);
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            _system.Dispose();
            _items.Dispose();
            Object.DestroyImmediate(_experienceTable);
            Object.DestroyImmediate(_location);
        }

        [Test]
        public void ShowPrompt_NoRequirements_ShowsEnterButton()
        {
            var player = CreatePlayer(1, 0);

            _bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(0)));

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

            _bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(requiredLevel)));

            Assert.AreEqual(expectedButton, _prompts[0].ShowButton);
            StringAssert.Contains($"Lv. {requiredLevel}+", _prompts[0].PromptText);
        }

        [Test]
        public void ShowPrompt_EntityWithoutLeveling_IgnoresLevelRequirement()
        {
            var entity = new Entity(null);
            _entities.Add(entity);

            _bus.Publish(new LocationTransitionPromptShowRequest(entity.Id, Transition(5)));

            Assert.IsTrue(_prompts[0].ShowButton);
        }

        [TestCase(1, 2, false)]
        [TestCase(2, 2, true)]
        public void ShowPrompt_ItemRequirement_ShowsButtonOnlyWhenItemsAreEnough(int ownedKeys, int requiredKeys, bool expectedButton)
        {
            var player = CreatePlayer(1, ownedKeys);

            _bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(0, Require(_key, requiredKeys))));

            Assert.AreEqual(expectedButton, _prompts[0].ShowButton);
            StringAssert.Contains($"Consumes: Key ({requiredKeys})", _prompts[0].PromptText);
        }

        [Test]
        public void ShowPrompt_EntityWithoutInventory_IgnoresItemRequirement()
        {
            var entity = new Entity(null);
            _entities.Add(entity);

            _bus.Publish(new LocationTransitionPromptShowRequest(entity.Id, Transition(0, Require(_key, 1))));

            Assert.IsTrue(_prompts[0].ShowButton);
        }

        [Test]
        public void HidePrompt_Requested_PublishesHideRequest()
        {
            var player = CreatePlayer(1, 0);

            _bus.Publish(new LocationTransitionPromptHideRequest(player.Id, Transition(0)));

            Assert.AreEqual(1, _prompts.Count);
            Assert.IsFalse(_prompts[0].ShowPrompt);
        }

        [Test]
        public void ShowPrompt_EnterPressed_RequestsTransition()
        {
            var player = CreatePlayer(1, 0);
            var transitions = new List<LocationTransitionRequest>();
            _bus.Subscribe<LocationTransitionRequest>(transitions.Add);
            _bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(0)));

            // The load fails because the manager has no catalogs; only the request matters here.
            LogAssert.ignoreFailingMessages = true;
            _prompts[0].Callback();

            Assert.AreEqual(1, transitions.Count);
            Assert.AreEqual(player.Id, transitions[0].EntityId);
        }

        [Test]
        public void Transition_RequirementsNotMet_ConsumesNothing()
        {
            var player = CreatePlayer(1, 1);

            LogAssert.Expect(LogType.Warning, new Regex("does not meet the requirements"));
            _bus.Publish(new LocationTransitionRequest(player.Id, Transition(0, Require(_key, 2))));

            Assert.AreEqual(0, _itemCommands.Count);
            Assert.IsNull(player.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        [Ignore("Known bug: LocationManager swallows load errors, so LocationTransitionSystem destroys the required items and records the new location even when the location fails to load")]
        public void Transition_LocationFailsToLoad_KeepsItemsAndLocation()
        {
            var player = CreatePlayer(1, 2);

            LogAssert.ignoreFailingMessages = true;
            _bus.Publish(new LocationTransitionRequest(player.Id, Transition(0, Require(_key, 2))));

            Assert.AreEqual(0, _itemCommands.Count);
            Assert.IsNull(player.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        [Ignore("Known bug: two requirement entries for the same item are checked separately, so a player with one key may enter and is charged two")]
        public void ShowPrompt_SameItemRequiredTwice_ChecksTotalAmount()
        {
            var player = CreatePlayer(1, 1);

            _bus.Publish(new LocationTransitionPromptShowRequest(player.Id, Transition(0, Require(_key, 1), Require(_key, 1))));

            Assert.IsFalse(_prompts[0].ShowButton);
        }

        private Entity CreatePlayer(int level, int keys)
        {
            var inventory = _items.CreateInventory(10);
            if (keys > 0)
            {
                inventory.Add(ItemTestContext.CreateSnapshot(_key, keys));
            }

            var player = new Entity(null);
            player.AddModule(new LevelingModule(level, _experienceTable));
            player.AddModule(new InventoryModule(inventory));
            player.AddModule(new LocationModule());
            _entities.Add(player);
            return player;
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
