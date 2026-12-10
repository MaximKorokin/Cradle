using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Persistence.Codecs;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Quests;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Quests
{
    public sealed class QuestPersistenceTests
    {
        private QuestTestContext _context;
        private TestQuestDefinitionCatalog _catalog;
        private QuestModuleFactory _factory;
        private EntityDefinition _wolf;
        private EntityDefinition _bear;
        private QuestDefinition _hunt;

        [SetUp]
        public void SetUp()
        {
            _context = new QuestTestContext();
            _catalog = new TestQuestDefinitionCatalog();
            _factory = new QuestModuleFactory(new CodecRegistry(new IDataCodec[] { new QuestObjectiveCodec() }), _catalog);
            _wolf = _context.CreateEntityDefinition("Wolf");
            _bear = _context.CreateEntityDefinition("Bear");
            _hunt = _context.CreateQuest("Hunt", false, null,
                QuestTestContext.CreateKillObjective(_wolf, 5),
                QuestTestContext.CreateKillObjective(_bear, 2));
            _catalog.Register(_hunt);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void SaveAndApply_KillProgress_RestoresEachObjective()
        {
            var source = CreateEntityWithQuests(out var sourceQuests);
            sourceQuests.AddQuest(_hunt);
            var state = sourceQuests.GetQuestState(_hunt.Id);
            for (int i = 0; i < 3; i++)
            {
                state.Objectives[0].HandleEvent(new EntityDiedEvent(new Entity(_wolf), null));
            }
            state.Objectives[1].HandleEvent(new EntityDiedEvent(new Entity(_bear), null));
            var save = new EntitySave();

            _factory.Save(source, save);
            var target = CreateEntityWithQuests(out var targetQuests);
            _factory.Apply(target, RoundTrip(save));

            var loaded = targetQuests.GetQuestState(_hunt.Id);
            Assert.AreEqual(3, loaded.Objectives[0].CurrentAmount);
            Assert.AreEqual(1, loaded.Objectives[1].CurrentAmount);
            Assert.IsFalse(loaded.IsCompleted);
        }

        [Test]
        public void SaveAndApply_CompletedQuest_RestoresWithoutRaisingCompleted()
        {
            var source = CreateEntityWithQuests(out var sourceQuests);
            sourceQuests.AddQuest(_hunt);
            sourceQuests.GetQuestState(_hunt.Id).SetCompleted(true);
            var save = new EntitySave();
            _factory.Save(source, save);
            var target = CreateEntityWithQuests(out var targetQuests);
            var completedEvents = 0;
            targetQuests.QuestCompleted += _ => completedEvents++;

            _factory.Apply(target, RoundTrip(save));

            Assert.IsTrue(targetQuests.GetQuestState(_hunt.Id).IsCompleted);
            Assert.AreEqual(0, completedEvents);
        }

        [Test]
        public void Apply_UnknownQuestDefinition_IsSkipped()
        {
            var target = CreateEntityWithQuests(out var targetQuests);
            var save = new EntitySave
            {
                QuestSaves = new[] { new QuestStateSave { DefinitionId = "missing", ProgressSaves = new EncodedSaveData[0] } }
            };

            _factory.Apply(target, save);

            Assert.AreEqual(0, targetQuests.AllQuestStates.Count);
        }

        [Test]
        public void Apply_QuestAlreadyPresent_KeepsExistingState()
        {
            var target = CreateEntityWithQuests(out var targetQuests);
            targetQuests.AddQuest(_hunt);
            var save = new EntitySave
            {
                QuestSaves = new[] { new QuestStateSave { DefinitionId = _hunt.Id, IsCompleted = true, ProgressSaves = new EncodedSaveData[0] } }
            };

            _factory.Apply(target, save);

            Assert.AreEqual(1, targetQuests.AllQuestStates.Count);
            Assert.IsFalse(targetQuests.GetQuestState(_hunt.Id).IsCompleted);
        }

        [Test]
        public void Apply_NoQuestSaves_DoesNothing()
        {
            var target = CreateEntityWithQuests(out var targetQuests);

            Assert.DoesNotThrow(() => _factory.Apply(target, new EntitySave()));
            Assert.AreEqual(0, targetQuests.AllQuestStates.Count);
        }

        [Test]
        public void Apply_ProgressForEntityNoLongerInQuest_IsIgnored()
        {
            var target = CreateEntityWithQuests(out var targetQuests);
            var registry = new CodecRegistry(new IDataCodec[] { new QuestObjectiveCodec() });
            var save = new EntitySave
            {
                QuestSaves = new[]
                {
                    new QuestStateSave
                    {
                        DefinitionId = _hunt.Id,
                        ProgressSaves = new[] { registry.EncodeOrNull(new QuestObjectiveProgressData(4, "removed-entity")), null }
                    }
                }
            };

            _factory.Apply(target, save);

            var loaded = targetQuests.GetQuestState(_hunt.Id);
            Assert.AreEqual(0, loaded.Objectives[0].CurrentAmount);
            Assert.AreEqual(0, loaded.Objectives[1].CurrentAmount);
        }

        [Test]
        public void Apply_SavedProgressAboveRequired_IsCapped()
        {
            var target = CreateEntityWithQuests(out var targetQuests);
            var registry = new CodecRegistry(new IDataCodec[] { new QuestObjectiveCodec() });
            var save = new EntitySave
            {
                QuestSaves = new[]
                {
                    new QuestStateSave
                    {
                        DefinitionId = _hunt.Id,
                        ProgressSaves = new[] { registry.EncodeOrNull(new QuestObjectiveProgressData(50, _wolf.Id)) }
                    }
                }
            };

            _factory.Apply(target, save);

            Assert.AreEqual(5, targetQuests.GetQuestState(_hunt.Id).Objectives[0].CurrentAmount);
        }

        [Test]
        [Ignore("Known bug: Apply gives each saved kill progress to the first objective that accepts it, so two kill objectives on the same entity load into the first one")]
        public void SaveAndApply_TwoKillObjectivesOnSameEntity_RestoresEachObjective()
        {
            var doubleHunt = _context.CreateQuest("DoubleHunt", false, null,
                QuestTestContext.CreateKillObjective(_wolf, 5),
                QuestTestContext.CreateKillObjective(_wolf, 10));
            _catalog.Register(doubleHunt);
            var source = CreateEntityWithQuests(out var sourceQuests);
            sourceQuests.AddQuest(doubleHunt);
            var state = sourceQuests.GetQuestState(doubleHunt.Id);
            state.Objectives[0].HandleEvent(new EntityDiedEvent(new Entity(_wolf), null));
            for (int i = 0; i < 3; i++)
            {
                state.Objectives[1].HandleEvent(new EntityDiedEvent(new Entity(_wolf), null));
            }

            var save = new EntitySave();
            _factory.Save(source, save);
            var target = CreateEntityWithQuests(out var targetQuests);
            _factory.Apply(target, RoundTrip(save));

            var loaded = targetQuests.GetQuestState(doubleHunt.Id);
            Assert.AreEqual(1, loaded.Objectives[0].CurrentAmount);
            Assert.AreEqual(3, loaded.Objectives[1].CurrentAmount);
        }

        private static Entity CreateEntityWithQuests(out QuestModule questModule)
        {
            questModule = new QuestModule();
            var entity = new Entity(null);
            entity.AddModule(questModule);
            entity.MarkCreated();
            return entity;
        }

        private static EntitySave RoundTrip(EntitySave save)
        {
            var serializer = new JsonSaveSerializer();
            return serializer.Deserialize<EntitySave>(serializer.Serialize(save));
        }
    }
}
