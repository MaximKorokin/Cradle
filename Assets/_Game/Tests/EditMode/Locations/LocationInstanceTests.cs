using Assets._Game.Scripts.Locations;
using NUnit.Framework;
using System;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace Assets._Game.Tests.EditMode.Locations
{
    public sealed class LocationInstanceTests
    {
        private LocationDefinition _definition;
        private LocationEntranceDefinition _gate;
        private LocationInstance _location;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<LocationDefinition>();
            _definition.name = "Meadows";
            _gate = ScriptableObject.CreateInstance<LocationEntranceDefinition>();
            var entrances = new[]
            {
                new LocationEntrancePoint("camp", new Vector2(5f, 5f)),
                new LocationEntrancePoint("gate", new Vector2(7f, 1f)),
            };
            _location = new LocationInstance(_definition, 1, new Vector2(1000f, 0f), entrances, null);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_definition);
            Object.DestroyImmediate(_gate);
        }

        [Test]
        public void ToWorld_SlotOneOrigin_AddsOrigin()
        {
            var world = _location.ToWorld(new Vector2(3f, 4f));
            var local = _location.ToLocal(world);

            Assert.AreEqual(new Vector2(1003f, 4f), world);
            Assert.AreEqual(new Vector2(3f, 4f), local);
        }

        [Test]
        public void GetWorldPosition_LocalPosition_IgnoresEntrance()
        {
            var position = _location.GetWorldPosition(new LocationPlacement(_definition, "gate", new Vector2(1f, 2f)));

            Assert.AreEqual(new Vector2(1001f, 2f), position);
        }

        [Test]
        public void GetWorldPosition_KnownEntrance_ReturnsEntranceInWorld()
        {
            var position = _location.GetWorldPosition(new LocationPlacement(_definition, "gate"));

            Assert.AreEqual(new Vector2(1007f, 1f), position);
        }

        [Test]
        public void GetWorldPosition_UnknownEntrance_WarnsAndUsesFirstEntrance()
        {
            LogAssert.Expect(LogType.Warning, new Regex("has no entrance 'missing'"));
            var position = _location.GetWorldPosition(new LocationPlacement(_definition, "missing"));

            Assert.AreEqual(new Vector2(1005f, 5f), position);
        }

        [Test]
        public void GetWorldPosition_NoEntranceGiven_UsesFirstEntrance()
        {
            var position = _location.GetWorldPosition(new LocationPlacement(_definition));

            Assert.AreEqual(new Vector2(1005f, 5f), position);
        }

        [Test]
        public void GetWorldPosition_LocationWithoutEntrances_LogsErrorAndReturnsOrigin()
        {
            var location = new LocationInstance(_definition, 1, new Vector2(1000f, 0f), Array.Empty<LocationEntrancePoint>(), null);

            LogAssert.Expect(LogType.Error, new Regex("has no entrances"));
            var position = location.GetWorldPosition(new LocationPlacement(_definition));

            Assert.AreEqual(new Vector2(1000f, 0f), position);
        }

        [Test]
        public void FromTransition_TransitionWithEntrance_CopiesLocationAndEntranceId()
        {
            var placement = LocationPlacement.FromTransition(new LocationTransitionData(_definition, _gate));

            Assert.AreSame(_definition, placement.Location);
            Assert.AreEqual(_gate.Id, placement.EntranceId);
            Assert.IsNull(placement.LocalPosition);
        }

        [Test]
        public void FromTransition_NoEntrance_LeavesEntranceIdNull()
        {
            var placement = LocationPlacement.FromTransition(new LocationTransitionData(_definition));

            Assert.AreSame(_definition, placement.Location);
            Assert.IsNull(placement.EntranceId);
        }
    }
}
