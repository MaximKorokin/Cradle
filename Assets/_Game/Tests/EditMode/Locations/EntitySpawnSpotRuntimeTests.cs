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

            var runtime = definition.CreateRuntime("spot-1", new Vector2(4f, 5f));

            CollectionAssert.AreEqual(new[] { _wolf, _bear }, runtime.EntityDefinitions);
            Assert.AreEqual(new Vector2(4f, 5f), runtime.LocalCenter);
            Assert.AreEqual(3f, runtime.Radius);
        }

        [Test]
        public void CreateRuntime_GivenId_KeepsIt()
        {
            var definition = CreateSpot(1f, true, Entry(_wolf, 1, 0f));

            var runtime = definition.CreateRuntime("spot-1", Vector2.zero);

            Assert.AreEqual("spot-1", runtime.Id);
        }

        [Test]
        public void TryReserveSlot_NewSpot_ReservesEntryCount()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 3, 10f)).CreateRuntime("spot-1", Vector2.zero);

            var available = ReserveAll(runtime, _wolf.Id);

            Assert.AreEqual(3, available);
        }

        [Test]
        public void TryReserveSlot_ZeroCount_ReservesNothing()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 0, 10f)).CreateRuntime("spot-1", Vector2.zero);

            var available = ReserveAll(runtime, _wolf.Id);

            Assert.AreEqual(0, available);
        }

        [Test]
        public void TryReserveSlot_UnknownDefinition_LogsErrorAndReservesNothing()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 10f)).CreateRuntime("spot-1", Vector2.zero);

            LogAssert.Expect(LogType.Error, new Regex("does not contain an entry"));
            var available = ReserveAll(runtime, _bear.Id);

            Assert.AreEqual(0, available);
        }

        [Test]
        public void TryReserveSlot_OneOfSeveral_TakesSlotOnlyFromThatDefinition()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 2, 10f), Entry(_bear, 1, 10f)).CreateRuntime("spot-1", Vector2.zero);

            runtime.TryReserveSlot(_wolf.Id, out _);

            Assert.AreEqual(1, ReserveAll(runtime, _wolf.Id));
            Assert.AreEqual(1, ReserveAll(runtime, _bear.Id));
        }

        [Test]
        public void TryReserveSlot_TwoFreeSlots_ReturnsLowestIndexFirst()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 2, 10f)).CreateRuntime("spot-1", Vector2.zero);

            var firstReserved = runtime.TryReserveSlot(_wolf.Id, out var firstSlot);
            var secondReserved = runtime.TryReserveSlot(_wolf.Id, out var secondSlot);
            var thirdReserved = runtime.TryReserveSlot(_wolf.Id, out _);

            Assert.IsTrue(firstReserved);
            Assert.AreEqual(0, firstSlot);
            Assert.IsTrue(secondReserved);
            Assert.AreEqual(1, secondSlot);
            Assert.IsFalse(thirdReserved);
        }

        [Test]
        public void TryReserveSlot_NoFreeSlots_ReturnsFalse()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 10f)).CreateRuntime("spot-1", Vector2.zero);
            runtime.TryReserveSlot(_wolf.Id, out _);

            var reserved = runtime.TryReserveSlot(_wolf.Id, out _);

            Assert.IsFalse(reserved);
            Assert.AreEqual(0, ReserveAll(runtime, _wolf.Id));
        }

        [Test]
        public void ReleaseSlot_WithRespawnTime_KeepsSlotOnCooldown()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 10f)).CreateRuntime("spot-1", Vector2.zero);
            runtime.TryReserveSlot(_wolf.Id, out var slot);

            runtime.ReleaseSlot(_wolf.Id, slot);

            Assert.AreEqual(0, ReserveAll(runtime, _wolf.Id));
        }

        [Test]
        public void ReleaseSlot_WithoutRespawnTime_FreesSlotImmediately()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 0f)).CreateRuntime("spot-1", Vector2.zero);
            runtime.TryReserveSlot(_wolf.Id, out var slot);

            runtime.ReleaseSlot(_wolf.Id, slot);

            Assert.AreEqual(1, ReserveAll(runtime, _wolf.Id));
        }

        [Test]
        public void ReleaseSlot_MergedEntriesWithDifferentRespawnTimes_StartsReleasedSlotCooldown()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 0f), Entry(_wolf, 1, 100f)).CreateRuntime("spot-1", Vector2.zero);
            runtime.TryReserveSlot(_wolf.Id, out var fastSlot);
            runtime.TryReserveSlot(_wolf.Id, out var slowSlot);

            runtime.ReleaseSlot(_wolf.Id, slowSlot);
            var availableAfterSlowRelease = ReserveAll(runtime, _wolf.Id);
            runtime.ReleaseSlot(_wolf.Id, fastSlot);
            var availableAfterFastRelease = ReserveAll(runtime, _wolf.Id);

            Assert.AreEqual(0, availableAfterSlowRelease);
            Assert.AreEqual(1, availableAfterFastRelease);
        }

        [Test]
        public void ReleaseSlot_FreeSlot_LogsError()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 0f)).CreateRuntime("spot-1", Vector2.zero);

            LogAssert.Expect(LogType.Error, new Regex("cannot release slot 0"));
            runtime.ReleaseSlot(_wolf.Id, 0);

            Assert.AreEqual(1, ReserveAll(runtime, _wolf.Id));
        }

        [Test]
        public void ReleaseSlot_SlotOutOfRange_LogsError()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 1, 0f)).CreateRuntime("spot-1", Vector2.zero);

            LogAssert.Expect(LogType.Error, new Regex("has no slot 3"));
            runtime.ReleaseSlot(_wolf.Id, 3);

            Assert.AreEqual(1, ReserveAll(runtime, _wolf.Id));
        }

        [Test]
        public void TryReserveSlot_RespawnDisabledNewSpot_AllowsFirstSpawn()
        {
            var runtime = CreateSpot(1f, false, Entry(_wolf, 2, 0f)).CreateRuntime("spot-1", Vector2.zero);

            var available = ReserveAll(runtime, _wolf.Id);

            Assert.AreEqual(2, available);
        }

        [Test]
        public void TryReserveSlot_RespawnDisabledAfterDeath_ReservesNothing()
        {
            var runtime = CreateSpot(1f, false, Entry(_wolf, 1, 0f)).CreateRuntime("spot-1", Vector2.zero);
            runtime.TryReserveSlot(_wolf.Id, out var slot);
            runtime.ReleaseSlot(_wolf.Id, slot);

            var available = ReserveAll(runtime, _wolf.Id);

            Assert.AreEqual(0, available);
        }

        [Test]
        public void CreateRuntime_DuplicateEntries_ListsDefinitionOnceWithAllSlots()
        {
            var runtime = CreateSpot(1f, true, Entry(_wolf, 2, 0f), Entry(_wolf, 1, 0f)).CreateRuntime("spot-1", Vector2.zero);

            var available = ReserveAll(runtime, _wolf.Id);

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

        /// <summary>Reserves every slot that is free now and returns how many there were.</summary>
        private static int ReserveAll(EntitySpawnSpotRuntime runtime, string entityDefinitionId)
        {
            var reserved = 0;
            while (runtime.TryReserveSlot(entityDefinitionId, out _))
            {
                reserved++;
            }
            return reserved;
        }

        private static EntitySpawnEntry Entry(EntityDefinition definition, int count, float respawnTime)
        {
            return new EntitySpawnEntry { EntityDefinition = definition, Count = count, RespawnTime = respawnTime };
        }
    }
}
