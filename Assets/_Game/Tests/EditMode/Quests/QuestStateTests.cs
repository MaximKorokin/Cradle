using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Items;
using Assets._Game.Scripts.Items.Inventory;
using Assets._Game.Scripts.Quests;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Quests
{
    public sealed class QuestStateTests
    {
        private QuestTestContext _context;
        private EntityDefinition _wolf;
        private EntityDefinition _bear;

        [SetUp]
        public void SetUp()
        {
            _context = new QuestTestContext();
            _wolf = _context.CreateEntityDefinition("Wolf");
            _bear = _context.CreateEntityDefinition("Bear");
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void Constructor_CreatesProgressPerObjective()
        {
            var quest = _context.CreateQuest("Hunt", false, null,
                QuestTestContext.CreateKillObjective(_wolf, 3),
                QuestTestContext.CreateKillObjective(_bear, 1));

            var state = new QuestState(quest);

            Assert.AreEqual(2, state.Objectives.Length);
            Assert.AreEqual(0, state.Objectives[0].CurrentAmount);
            Assert.AreEqual(3, state.Objectives[0].RequiredAmount);
            Assert.IsFalse(state.AreObjectivesCompleted);
            Assert.IsFalse(state.IsCompleted);
        }

        [Test]
        public void Constructor_NoObjectives_ObjectivesAreCompleted()
        {
            var state = new QuestState(_context.CreateQuest("Talk", false, null));

            Assert.IsTrue(state.AreObjectivesCompleted);
        }

        [Test]
        public void KillObjective_MatchingVictim_IncrementsProgress()
        {
            var state = new QuestState(_context.CreateQuest("Hunt", false, null, QuestTestContext.CreateKillObjective(_wolf, 3)));
            var updates = 0;
            state.Updated += _ => updates++;

            state.Objectives[0].HandleEvent(Died(_wolf));
            state.Objectives[0].HandleEvent(Died(_wolf));

            Assert.AreEqual(2, state.Objectives[0].CurrentAmount);
            Assert.AreEqual(2, updates);
            Assert.IsFalse(state.AreObjectivesCompleted);
        }

        [Test]
        public void KillObjective_OtherVictim_IsIgnored()
        {
            var state = new QuestState(_context.CreateQuest("Hunt", false, null, QuestTestContext.CreateKillObjective(_wolf, 3)));

            state.Objectives[0].HandleEvent(Died(_bear));

            Assert.AreEqual(0, state.Objectives[0].CurrentAmount);
        }

        [Test]
        public void KillObjective_MoreKillsThanRequired_CapsAtRequired()
        {
            var state = new QuestState(_context.CreateQuest("Hunt", false, null, QuestTestContext.CreateKillObjective(_wolf, 2)));

            for (int i = 0; i < 5; i++)
            {
                state.Objectives[0].HandleEvent(Died(_wolf));
            }

            Assert.AreEqual(2, state.Objectives[0].CurrentAmount);
            Assert.IsTrue(state.Objectives[0].IsCompleted);
        }

        [Test]
        public void ObjectivesCompleted_RaisedOnlyWhenAllObjectivesAreDone()
        {
            var state = new QuestState(_context.CreateQuest("Hunt", false, null,
                QuestTestContext.CreateKillObjective(_wolf, 1),
                QuestTestContext.CreateKillObjective(_bear, 1)));
            var completedEvents = 0;
            state.ObjectivesCompleted += _ => completedEvents++;

            state.Objectives[0].HandleEvent(Died(_wolf));
            var afterFirst = completedEvents;
            state.Objectives[1].HandleEvent(Died(_bear));

            Assert.AreEqual(0, afterFirst);
            Assert.AreEqual(1, completedEvents);
            Assert.IsTrue(state.AreObjectivesCompleted);
        }

        [Test]
        public void ObjectivesCompleted_ExtraProgressAfterCompletion_NotRaisedAgain()
        {
            var state = new QuestState(_context.CreateQuest("Hunt", false, null, QuestTestContext.CreateKillObjective(_wolf, 1)));
            var completedEvents = 0;
            state.ObjectivesCompleted += _ => completedEvents++;

            state.Objectives[0].HandleEvent(Died(_wolf));
            state.Objectives[0].HandleEvent(Died(_wolf));

            Assert.AreEqual(1, completedEvents);
        }

        [Test]
        public void SetCompleted_CalledTwice_RaisesCompletedOnce()
        {
            var state = new QuestState(_context.CreateQuest("Hunt", false, null, QuestTestContext.CreateKillObjective(_wolf, 1)));
            var completed = 0;
            state.Completed += _ => completed++;

            state.SetCompleted(true);
            state.SetCompleted(true);

            Assert.AreEqual(1, completed);
            Assert.IsTrue(state.IsCompleted);
        }

        [Test]
        public void SetCompleted_Silent_CompletesWithoutEvent()
        {
            var state = new QuestState(_context.CreateQuest("Hunt", false, null, QuestTestContext.CreateKillObjective(_wolf, 1)));
            var completed = 0;
            state.Completed += _ => completed++;

            state.SetCompleted(true, silent: true);

            Assert.AreEqual(0, completed);
            Assert.IsTrue(state.IsCompleted);
        }

        [Test]
        public void ItemsObjective_Initialize_CountsItemsAlreadyInInventory()
        {
            var herb = _context.Items.CreateItem("Herb", 10);
            var entity = CreateEntityWithInventory(4, out var inventory);
            inventory.Add(ItemTestContext.CreateSnapshot(herb, 3));
            var state = new QuestState(_context.CreateQuest("Gather", false, null, QuestTestContext.CreateItemsObjective(herb, 5)));

            state.Objectives[0].Initialize(entity);

            Assert.AreEqual(3, state.Objectives[0].CurrentAmount);
        }

        [Test]
        public void ItemsObjective_InventoryChangesForItem_TracksCountBothWays()
        {
            var herb = _context.Items.CreateItem("Herb", 10);
            CreateEntityWithInventory(4, out var inventory);
            var state = new QuestState(_context.CreateQuest("Gather", false, null, QuestTestContext.CreateItemsObjective(herb, 5)));
            inventory.InventoryChanged += change => state.Objectives[0].HandleEvent(new InventoryChangedEvent(inventory, change));

            inventory.Add(ItemTestContext.CreateSnapshot(herb, 7));
            var afterAdd = state.Objectives[0].CurrentAmount;
            var completedAfterAdd = state.AreObjectivesCompleted;
            inventory.Remove(ItemKey.From(herb, null), 4);

            Assert.AreEqual(5, afterAdd);
            Assert.IsTrue(completedAfterAdd);
            Assert.AreEqual(3, state.Objectives[0].CurrentAmount);
            Assert.IsFalse(state.AreObjectivesCompleted);
        }

        [Test]
        public void ItemsObjective_AllItemsRemoved_DropsProgressToZero()
        {
            var herb = _context.Items.CreateItem("Herb", 10);
            CreateEntityWithInventory(4, out var inventory);
            var state = new QuestState(_context.CreateQuest("Gather", false, null, QuestTestContext.CreateItemsObjective(herb, 5)));
            inventory.InventoryChanged += change => state.Objectives[0].HandleEvent(new InventoryChangedEvent(inventory, change));

            inventory.Add(ItemTestContext.CreateSnapshot(herb, 3));
            inventory.Remove(ItemKey.From(herb, null), 3);

            Assert.AreEqual(0, state.Objectives[0].CurrentAmount);
        }

        [Test]
        public void ItemsObjective_OtherItemChanged_IsIgnored()
        {
            var herb = _context.Items.CreateItem("Herb", 10);
            var stone = _context.Items.CreateItem("Stone", 10);
            CreateEntityWithInventory(4, out var inventory);
            var state = new QuestState(_context.CreateQuest("Gather", false, null, QuestTestContext.CreateItemsObjective(herb, 5)));
            var updates = 0;
            state.Updated += _ => updates++;
            inventory.InventoryChanged += change => state.Objectives[0].HandleEvent(new InventoryChangedEvent(inventory, change));

            inventory.Add(ItemTestContext.CreateSnapshot(stone, 3));

            Assert.AreEqual(0, updates);
        }

        [Test]
        public void LevelObjective_LevelChanged_TracksLevel()
        {
            var state = new QuestState(_context.CreateQuest("Grow", false, null, QuestTestContext.CreateLevelObjective(5)));

            state.Objectives[0].HandleEvent(new LevelChangedEvent(1, 4));
            var beforeTarget = state.AreObjectivesCompleted;
            state.Objectives[0].HandleEvent(new LevelChangedEvent(4, 6));

            Assert.IsFalse(beforeTarget);
            Assert.AreEqual(5, state.Objectives[0].CurrentAmount);
            Assert.IsTrue(state.AreObjectivesCompleted);
        }

        [Test]
        public void Snapshot_ReflectsProgress()
        {
            var state = new QuestState(_context.CreateQuest("Hunt", false, null, QuestTestContext.CreateKillObjective(_wolf, 3)));
            state.Objectives[0].HandleEvent(Died(_wolf));

            var objectives = state.Snapshot.GetObjectives();

            Assert.AreEqual(1, objectives[0].CurrentAmount);
            Assert.AreEqual(3, objectives[0].RequiredAmount);
        }

        [Test]
        public void Snapshot_OfDefinition_HasZeroProgress()
        {
            var quest = _context.CreateQuest("Hunt", false, null, QuestTestContext.CreateKillObjective(_wolf, 3));

            var objectives = new QuestStateSnapshot(quest).GetObjectives();

            Assert.AreEqual(0, objectives[0].CurrentAmount);
            Assert.AreEqual(3, objectives[0].RequiredAmount);
        }

        private Entity CreateEntityWithInventory(int capacity, out InventoryModel inventory)
        {
            inventory = _context.Items.CreateInventory(capacity);
            var entity = new Entity(null);
            entity.AddModule(new InventoryModule(inventory));
            return entity;
        }


        private static EntityDiedEvent Died(EntityDefinition victim)
        {
            return new EntityDiedEvent(new Entity(victim), null);
        }
    }
}
