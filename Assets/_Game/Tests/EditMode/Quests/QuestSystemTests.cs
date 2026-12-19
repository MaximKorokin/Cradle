using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Commands;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Quests;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Quests
{
    public sealed class QuestSystemTests
    {
        private QuestTestContext _context;
        private GlobalEventBus _globalBus;
        private EntityRepository _repository;
        private TestQuestDefinitionCatalog _catalog;
        private QuestSystem _system;
        private EntityDefinition _wolf;
        private ItemDefinition _potion;
        private List<ItemCommandRequest> _itemCommands;
        private List<AddExperienceRequest> _experienceRequests;

        [SetUp]
        public void SetUp()
        {
            _context = new QuestTestContext();
            _globalBus = new GlobalEventBus();
            _repository = new EntityRepository();
            _catalog = new TestQuestDefinitionCatalog();
            _system = new QuestSystem(_globalBus, _repository, _context.Items.ItemStackFactory, _catalog);
            _wolf = _context.CreateEntityDefinition("Wolf");
            _potion = _context.Items.CreateItem("Potion", 1);
            _itemCommands = new List<ItemCommandRequest>();
            _experienceRequests = new List<AddExperienceRequest>();
            _globalBus.Subscribe<ItemCommandRequest>(_itemCommands.Add);
            _globalBus.Subscribe<AddExperienceRequest>(_experienceRequests.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            _context.Dispose();
        }

        [Test]
        public void QuestAddRequest_AddsQuestOnce()
        {
            var quest = RegisterQuest(false, null, 2);
            var player = CreatePlayer(4, out var quests, out _);

            player.Publish(new QuestAddRequest(quest.Id));
            player.Publish(new QuestAddRequest(quest.Id));

            Assert.AreEqual(1, quests.AllQuestStates.Count);
        }

        [Test]
        public void EntityDied_KilledByPlayer_AdvancesKillObjective()
        {
            var quest = RegisterQuest(false, null, 2);
            var player = CreatePlayer(4, out var quests, out _);
            player.Publish(new QuestAddRequest(quest.Id));

            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));

            Assert.AreEqual(1, quests.GetQuestState(quest.Id).Objectives[0].CurrentAmount);
        }

        [Test]
        public void EntityDied_KilledBySomeoneElse_DoesNotAdvance()
        {
            var quest = RegisterQuest(false, null, 2);
            var player = CreatePlayer(4, out var quests, out _);
            var other = CreatePlayer(4, out _, out _);
            player.Publish(new QuestAddRequest(quest.Id));

            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), other));
            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), null));

            Assert.AreEqual(0, quests.GetQuestState(quest.Id).Objectives[0].CurrentAmount);
        }

        [Test]
        public void AutoCompletableQuest_ObjectivesDone_CompletesAndRequestsItemReward()
        {
            var quest = RegisterQuest(true, new QuestReward(0, new[] { _potion }), 1);
            var player = CreatePlayer(4, out var quests, out _);
            player.Publish(new QuestAddRequest(quest.Id));

            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));

            Assert.IsTrue(quests.GetQuestState(quest.Id).IsCompleted);
            Assert.AreEqual(1, CountRequestedPotions(player));
        }

        [Test]
        public void AutoCompletableQuest_ObjectivesDoneFromStart_CompletesOnAdd()
        {
            var quest = RegisterQuest(true, null, 0);
            var player = CreatePlayer(4, out var quests, out _);

            player.Publish(new QuestAddRequest(quest.Id));

            Assert.IsTrue(quests.GetQuestState(quest.Id).IsCompleted);
        }

        [Test]
        public void AutoCompletableQuest_WithoutObjectives_CompletesOnAdd()
        {
            var quest = _context.CreateQuest("Talk", true, new QuestReward(0, new[] { _potion }));
            _catalog.Register(quest);
            var player = CreatePlayer(4, out var quests, out _);

            player.Publish(new QuestAddRequest(quest.Id));

            Assert.IsTrue(quests.GetQuestState(quest.Id).IsCompleted);
            Assert.AreEqual(1, CountRequestedPotions(player));
        }

        [Test]
        public void ManualQuest_ObjectivesDone_WaitsForCompleteRequest()
        {
            var quest = RegisterQuest(false, new QuestReward(0, new[] { _potion }), 1);
            var player = CreatePlayer(4, out var quests, out _);
            player.Publish(new QuestAddRequest(quest.Id));
            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));
            var completedBeforeRequest = quests.GetQuestState(quest.Id).IsCompleted;

            player.Publish(new QuestCompleteRequest(quest.Id));

            Assert.IsFalse(completedBeforeRequest);
            Assert.IsTrue(quests.GetQuestState(quest.Id).IsCompleted);
            Assert.AreEqual(1, CountRequestedPotions(player));
        }

        [Test]
        public void CompleteRequest_RepeatedForCompletedQuest_GivesRewardOnce()
        {
            var quest = RegisterQuest(false, new QuestReward(0, new[] { _potion }), 1);
            var player = CreatePlayer(4, out _, out _);
            player.Publish(new QuestAddRequest(quest.Id));
            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));

            player.Publish(new QuestCompleteRequest(quest.Id));
            player.Publish(new QuestCompleteRequest(quest.Id));

            Assert.AreEqual(1, CountRequestedPotions(player));
        }

        [Test]
        public void CompleteRequest_QuestNotTaken_LogsErrorAndDoesNothing()
        {
            var quest = RegisterQuest(false, null, 1);
            var player = CreatePlayer(4, out var quests, out _);
            LogAssert.Expect(LogType.Error, new Regex("Cannot complete quest"));

            player.Publish(new QuestCompleteRequest(quest.Id));

            Assert.AreEqual(0, quests.AllQuestStates.Count);
        }

        [Test]
        public void CompletedQuest_FurtherKills_DoNotChangeProgress()
        {
            var quest = RegisterQuest(true, null, 2);
            var player = CreatePlayer(4, out var quests, out _);
            player.Publish(new QuestAddRequest(quest.Id));
            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));
            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));
            var updates = 0;
            quests.QuestUpdated += _ => updates++;

            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));

            Assert.IsTrue(quests.GetQuestState(quest.Id).IsCompleted);
            Assert.AreEqual(0, updates);
        }

        [Test]
        public void ExperienceReward_QuestCompleted_RequestsQuestExperience()
        {
            var quest = RegisterQuest(true, new QuestReward(30, null), 1);
            var player = CreatePlayer(4, out _, out _);
            player.Publish(new QuestAddRequest(quest.Id));

            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));

            Assert.AreEqual(1, _experienceRequests.Count);
            Assert.AreEqual(player, _experienceRequests[0].Target);
            Assert.AreEqual(30, _experienceRequests[0].Experience);
            Assert.AreEqual(ExperienceSource.Quest, _experienceRequests[0].Source);
            Assert.IsNull(_experienceRequests[0].SourceEntity);
        }

        [Test]
        public void ItemReward_EntityWithoutInventoryAndPosition_LogsWarningAndRequestsNothing()
        {
            var quest = _context.CreateQuest("Talk", true, new QuestReward(0, new[] { _potion }));
            _catalog.Register(quest);
            var player = new Entity(null);
            player.AddModule(new QuestModule());
            player.MarkCreated();
            _repository.Add(player);
            LogAssert.Expect(LogType.Warning, new Regex("Cannot give item rewards of quest.*neither inventory nor position"));

            player.Publish(new QuestAddRequest(quest.Id));

            Assert.AreEqual(0, _itemCommands.Count);
        }

        [Test]
        public void ItemReward_EntityWithoutInventory_LogsWarningAndDropsItemsNextToIt()
        {
            var quest = _context.CreateQuest("Talk", true, new QuestReward(0, new[] { _potion }));
            _catalog.Register(quest);
            var player = new Entity(null);
            player.AddModule(new QuestModule());
            var spatialModule = new SpatialModule();
            player.AddModule(spatialModule);
            spatialModule.SynchronizePosition(new Vector2(2f, 3f));
            player.MarkCreated();
            _repository.Add(player);
            var drops = new List<LootItemDropRequest>();
            _globalBus.Subscribe<LootItemDropRequest>(drops.Add);
            LogAssert.Expect(LogType.Warning, new Regex("are dropped next to entity"));

            player.Publish(new QuestAddRequest(quest.Id));

            Assert.AreEqual(0, _itemCommands.Count);
            Assert.AreEqual(1, drops.Count);
            Assert.AreSame(_potion, drops[0].ItemDefinition);
            Assert.AreEqual(1, drops[0].Amount);
            Assert.AreEqual(new Vector2(2f, 3f), drops[0].Position);
        }

        [Test]
        public void ItemsObjective_AddedWhenItemsAlreadyOwned_StartsWithCurrentCount()
        {
            var herb = _context.Items.CreateItem("Herb", 10);
            var quest = _context.CreateQuest("Gather", false, null, QuestTestContext.CreateItemsObjective(herb, 5));
            _catalog.Register(quest);
            var player = CreatePlayer(4, out var quests, out var inventory);
            inventory.Add(ItemTestContext.CreateSnapshot(herb, 4));

            player.Publish(new QuestAddRequest(quest.Id));
            inventory.Add(ItemTestContext.CreateSnapshot(herb, 1));

            Assert.IsTrue(quests.GetQuestState(quest.Id).AreObjectivesCompleted);
        }

        [Test]
        public void CompleteRequest_ObjectivesNotDone_DoesNotComplete()
        {
            var quest = RegisterQuest(false, new QuestReward(0, new[] { _potion }), 2);
            var player = CreatePlayer(4, out var quests, out _);
            player.Publish(new QuestAddRequest(quest.Id));

            player.Publish(new QuestCompleteRequest(quest.Id));

            Assert.IsFalse(quests.GetQuestState(quest.Id).IsCompleted);
            Assert.AreEqual(0, CountRequestedPotions(player));
        }

        [Test]
        public void AddRequest_UnknownQuestId_DoesNotThrow()
        {
            var player = CreatePlayer(4, out var quests, out _);
            LogAssert.Expect(LogType.Error, new Regex("Cannot add quest missing"));

            Assert.DoesNotThrow(() => player.Publish(new QuestAddRequest("missing")));
            Assert.AreEqual(0, quests.AllQuestStates.Count);
        }

        [Test]
        public void CompleteRequest_UnknownQuestId_DoesNotThrow()
        {
            var player = CreatePlayer(4, out _, out _);
            LogAssert.Expect(LogType.Error, new Regex("Cannot complete quest missing"));

            Assert.DoesNotThrow(() => player.Publish(new QuestCompleteRequest("missing")));
        }

        [Test]
        public void CompleteRequest_QuestWithoutObjectives_Completes()
        {
            var quest = _context.CreateQuest("Talk", false, null);
            _catalog.Register(quest);
            var player = CreatePlayer(4, out var quests, out _);
            player.Publish(new QuestAddRequest(quest.Id));

            player.Publish(new QuestCompleteRequest(quest.Id));

            Assert.IsTrue(quests.GetQuestState(quest.Id).IsCompleted);
        }

        private QuestDefinition RegisterQuest(bool isAutoCompletable, QuestReward reward, int requiredKills)
        {
            var quest = _context.CreateQuest("Hunt", isAutoCompletable, reward, QuestTestContext.CreateKillObjective(_wolf, requiredKills));
            _catalog.Register(quest);
            return quest;
        }

        private int CountRequestedPotions(Entity player)
        {
            var inventoryPath = ItemContainerPath.Inventory(player.Id);
            return _itemCommands
                .Select(request => request.Command)
                .OfType<AddItemCommand>()
                .Where(command => command.ToContainer == inventoryPath && command.Item.Definition == _potion)
                .Sum(command => command.Item.Amount);
        }

        private Entity CreatePlayer(int inventoryCapacity, out QuestModule quests, out InventoryModel inventory)
        {
            quests = new QuestModule();
            inventory = _context.Items.CreateInventory(inventoryCapacity);
            var player = new Entity(null);
            player.AddModule(quests);
            player.AddModule(new InventoryModule(inventory));
            player.MarkCreated();
            _repository.Add(player);
            return player;
        }
    }
}
