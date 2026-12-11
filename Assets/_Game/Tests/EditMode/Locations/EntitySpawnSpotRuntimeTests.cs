using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Locations.Markers;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Locations
{
    public sealed class EntitySpawnSpotRuntimeTests
    {
        private readonly List<ScriptableObject> _createdObjects = new();

        private EntityDefinition _wolf;
        private EntityDefinition _bear;

        [SetUp]
        public void SetUp()
        {
            _wolf = CreateEntityDefinition("Wolf");
            _bear = CreateEntityDefinition("Bear");
        }

        [TearDown]
        public void TearDown()
        {
            LogAssert.ignoreFailingMessages = false;
            foreach (var createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }
            _createdObjects.Clear();
        }

        [Test]
        public void Constructor_SeveralEntries_ExposesDefinitionsCenterAndRadius()
        {
            var definition = CreateSpot(3f, true, Entry(_wolf, 2, 10f), Entry(_bear, 1, 10f));

            var runtime = definition.CreateRuntime(new Vector2(4f, 5f));

            CollectionAssert.AreEqual(new[] { _wolf, _bear }, runtime.EntityDefinitions);
            Assert.AreEqual(new Vector3(4f, 5f, 0f), runtime.Center);
            Assert.AreEqual(3f, runtime.Radius);
        }

        [Test]
        public void CreateRuntime_CalledTwice_GivesDifferentIds()
        {
            var definition = CreateSpot(1f, true, Entry(_wolf, 1, 0f));

            var first = definition.CreateRuntime(Vector2.zero);
            var second = definition.CreateRuntime(Vector2.zero);

            Assert.AreNotEqual(first.Id, second.Id);
        }

        [Test]
        public void GetAvailableSpawnsAmount_NewSpot_EqualsEntryCount()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 3, 10f)).CreateRuntime(Vector2.zero);

            var available = runtime.GetAvailableSpawnsAmount(_wolf.Id);

            Assert.AreEqual(3, available);
        }

        [Test]
        public void GetAvailableSpawnsAmount_ZeroCount_ReturnsZero()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 0, 10f)).CreateRuntime(Vector2.zero);

            var available = runtime.GetAvailableSpawnsAmount(_wolf.Id);

            Assert.AreEqual(0, available);
        }

        [Test]
        public void GetAvailableSpawnsAmount_UnknownDefinition_LogsErrorAndReturnsZero()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 10f)).CreateRuntime(Vector2.zero);

            LogAssert.Expect(LogType.Error, new Regex("does not contain an entry"));
            var available = runtime.GetAvailableSpawnsAmount(_bear.Id);

            Assert.AreEqual(0, available);
        }

        [Test]
        public void MarkSpawned_OneOfSeveral_DecreasesAvailableOnlyForThatDefinition()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 2, 10f), Entry(_bear, 1, 10f)).CreateRuntime(Vector2.zero);

            runtime.MarkSpawned(_wolf.Id);

            Assert.AreEqual(1, runtime.GetAvailableSpawnsAmount(_wolf.Id));
            Assert.AreEqual(1, runtime.GetAvailableSpawnsAmount(_bear.Id));
        }

        [Test]
        public void MarkSpawned_NoFreeSlots_LogsErrorAndKeepsZeroAvailable()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 10f)).CreateRuntime(Vector2.zero);
            runtime.MarkSpawned(_wolf.Id);

            LogAssert.Expect(LogType.Error, new Regex("no available spawn slots"));
            runtime.MarkSpawned(_wolf.Id);

            Assert.AreEqual(0, runtime.GetAvailableSpawnsAmount(_wolf.Id));
        }

        [Test]
        public void MarkDespawned_WithRespawnTime_KeepsSlotOnCooldown()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 10f)).CreateRuntime(Vector2.zero);
            runtime.MarkSpawned(_wolf.Id);

            runtime.MarkDespawned(_wolf.Id);

            Assert.AreEqual(0, runtime.GetAvailableSpawnsAmount(_wolf.Id));
        }

        [Test]
        public void MarkDespawned_WithoutRespawnTime_FreesSlotImmediately()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 0f)).CreateRuntime(Vector2.zero);
            runtime.MarkSpawned(_wolf.Id);

            runtime.MarkDespawned(_wolf.Id);

            Assert.AreEqual(1, runtime.GetAvailableSpawnsAmount(_wolf.Id));
        }

        [Test]
        public void MarkDespawned_NothingSpawned_LogsError()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 0f)).CreateRuntime(Vector2.zero);

            LogAssert.Expect(LogType.Error, new Regex("no currently spawned entities"));
            runtime.MarkDespawned(_wolf.Id);

            Assert.AreEqual(1, runtime.GetAvailableSpawnsAmount(_wolf.Id));
        }

        [Test]
        public void GetAvailableSpawnsAmount_RespawnDisabledNewSpot_AllowsFirstSpawn()
        {
            var runtime = CreateSpot(1f, false, Entry(_wolf, 2, 0f)).CreateRuntime(Vector2.zero);

            var available = runtime.GetAvailableSpawnsAmount(_wolf.Id);

            Assert.AreEqual(2, available);
        }

        [Test]
        public void GetAvailableSpawnsAmount_RespawnDisabledAfterDeath_ReturnsZero()
        {
            var runtime = CreateSpot(1f, false, Entry(_wolf, 1, 0f)).CreateRuntime(Vector2.zero);
            runtime.MarkSpawned(_wolf.Id);
            runtime.MarkDespawned(_wolf.Id);

            var available = runtime.GetAvailableSpawnsAmount(_wolf.Id);

            Assert.AreEqual(0, available);
        }

        [Test]
        public void CreateRuntime_DuplicateEntries_KeepsAllSlotsOrReportsError()
        {
            var errors = new List<string>();
            void OnLog(string message, string stackTrace, LogType type)
            {
                if (type == LogType.Error)
                {
                    errors.Add(message);
                }
            }
            LogAssert.ignoreFailingMessages = true;
            Application.logMessageReceived += OnLog;

            var runtime = CreateSpot(1f, true, Entry(_wolf, 2, 0f), Entry(_wolf, 1, 0f)).CreateRuntime(Vector2.zero);
            var available = runtime.GetAvailableSpawnsAmount(_wolf.Id);

            Application.logMessageReceived -= OnLog;
            Assert.IsTrue(available == 3 || errors.Count > 0, $"Available spawns: {available}, errors: {errors.Count}");
        }

        [Test]
        public void CreateRuntime_DuplicateEntries_ListsDefinitionOnceWithAllSlots()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 2, 0f), Entry(_wolf, 1, 0f)).CreateRuntime(Vector2.zero);

            var available = runtime.GetAvailableSpawnsAmount(_wolf.Id);

            CollectionAssert.AreEqual(new[] { _wolf }, runtime.EntityDefinitions);
            Assert.AreEqual(3, available);
        }

        private EntityDefinition CreateEntityDefinition(string name)
        {
            var definition = ScriptableObject.CreateInstance<EntityDefinition>();
            definition.name = name;
            _createdObjects.Add(definition);
            return definition;
        }

        private EntitySpawnSpotDefinition CreateSpot(float radius, bool respawnEnabled, params EntitySpawnEntry[] entries)
        {
            var definition = ScriptableObject.CreateInstance<EntitySpawnSpotDefinition>();
            definition.name = "Spot";
            ItemTestContext.SetAutoProperty(definition, nameof(EntitySpawnSpotDefinition.Entities), entries);
            ItemTestContext.SetAutoProperty(definition, nameof(EntitySpawnSpotDefinition.Radius), radius);
            ItemTestContext.SetAutoProperty(definition, nameof(EntitySpawnSpotDefinition.RespawnEnabled), respawnEnabled);
            _createdObjects.Add(definition);
            return definition;
        }

        private static EntitySpawnEntry Entry(EntityDefinition definition, int count, float respawnTime)
        {
            return new EntitySpawnEntry { EntityDefinition = definition, Count = count, RespawnTime = respawnTime };
        }
    }
}
