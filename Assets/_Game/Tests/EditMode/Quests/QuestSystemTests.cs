using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Quests;
using NUnit.Framework;
using System.Collections.Generic;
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
        private QuestDefinitionCatalog _catalog;
        private QuestSystem _system;
        private EntityDefinition _wolf;
        private ItemDefinition _potion;
        private List<LootItemDropRequest> _dropRequests;

        [SetUp]
        public void SetUp()
        {
            _context = new QuestTestContext();
            _globalBus = new GlobalEventBus();
            _repository = new EntityRepository();
            _catalog = new QuestDefinitionCatalog();
            _system = new QuestSystem(_globalBus, _repository, _context.Items.ItemStackFactory, _catalog);
            _wolf = _context.CreateEntityDefinition("Wolf");
            _potion = _context.Items.CreateItem("Potion", 1);
            _dropRequests = new List<LootItemDropRequest>();
            _globalBus.Subscribe<LootItemDropRequest>(_dropRequests.Add);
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
        public void AutoCompletableQuest_ObjectivesDone_CompletesAndGivesItemReward()
        {
            var quest = RegisterQuest(true, new QuestReward(0, new[] { _potion }), 1);
            var player = CreatePlayer(4, out var quests, out var inventory);
            player.Publish(new QuestAddRequest(quest.Id));

            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));

            Assert.IsTrue(quests.GetQuestState(quest.Id).IsCompleted);
            Assert.AreEqual(1, inventory.Count(ItemKey.From(_potion, null)));
        }

        [Test]
        public void ManualQuest_ObjectivesDone_WaitsForCompleteRequest()
        {
            var quest = RegisterQuest(false, new QuestReward(0, new[] { _potion }), 1);
            var player = CreatePlayer(4, out var quests, out var inventory);
            player.Publish(new QuestAddRequest(quest.Id));
            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));
            var completedBeforeRequest = quests.GetQuestState(quest.Id).IsCompleted;

            player.Publish(new QuestCompleteRequest(quest.Id));

            Assert.IsFalse(completedBeforeRequest);
            Assert.IsTrue(quests.GetQuestState(quest.Id).IsCompleted);
            Assert.AreEqual(1, inventory.Count(ItemKey.From(_potion, null)));
        }

        [Test]
        public void CompleteRequest_RepeatedForCompletedQuest_GivesRewardOnce()
        {
            var quest = RegisterQuest(false, new QuestReward(0, new[] { _potion }), 1);
            var player = CreatePlayer(4, out _, out var inventory);
            player.Publish(new QuestAddRequest(quest.Id));
            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));

            player.Publish(new QuestCompleteRequest(quest.Id));
            player.Publish(new QuestCompleteRequest(quest.Id));

            Assert.AreEqual(1, inventory.Count(ItemKey.From(_potion, null)));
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
        public void ItemReward_InventoryFull_RequestsDropAtPlayerPosition()
        {
            var quest = RegisterQuest(true, new QuestReward(0, new[] { _potion }), 1);
            var player = CreatePlayer(1, out _, out var inventory);
            var spatial = new SpatialModule();
            player.AddModule(spatial);
            spatial.SynchronizePosition(new Vector2(2f, 3f));
            inventory.Add(new ItemStackSnapshot(_potion, new EmptyInstanceData(), 1));
            player.Publish(new QuestAddRequest(quest.Id));

            _globalBus.Publish(new EntityDiedEvent(new Entity(_wolf), player));

            Assert.AreEqual(1, _dropRequests.Count);
            Assert.AreEqual(_potion, _dropRequests[0].ItemDefinition);
            Assert.AreEqual(1, _dropRequests[0].Amount);
            Assert.AreEqual(new Vector2(2f, 3f), _dropRequests[0].Position);
        }

        [Test]
        public void ItemsObjective_AddedWhenItemsAlreadyOwned_StartsWithCurrentCount()
        {
            var herb = _context.Items.CreateItem("Herb", 10);
            var quest = _context.CreateQuest("Gather", false, null, QuestTestContext.CreateItemsObjective(herb, 5));
            QuestTestContext.Register(_catalog, quest);
            var player = CreatePlayer(4, out var quests, out var inventory);
            inventory.Add(new ItemStackSnapshot(herb, new EmptyInstanceData(), 4));

            player.Publish(new QuestAddRequest(quest.Id));
            inventory.Add(new ItemStackSnapshot(herb, new EmptyInstanceData(), 1));

            Assert.IsTrue(quests.GetQuestState(quest.Id).AreObjectivesCompleted);
        }

        private QuestDefinition RegisterQuest(bool isAutoCompletable, QuestReward reward, int requiredKills)
        {
            var quest = _context.CreateQuest("Hunt", isAutoCompletable, reward, QuestTestContext.CreateKillObjective(_wolf, requiredKills));
            QuestTestContext.Register(_catalog, quest);
            return quest;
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
