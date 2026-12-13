using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Locations;
using Assets._Game.Scripts.Shared;
using Assets._Game.Tests.EditMode.Locations;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class CameraFollowSystemTests
    {
        private LocationTestContext _context;
        private FakeCameraService _camera;
        private FakePlayerProvider _players;
        private CameraFollowSystem _system;

        [SetUp]
        public void SetUp()
        {
            _context = new LocationTestContext();
            _camera = new FakeCameraService();
            _players = new FakePlayerProvider();
            _system = new CameraFollowSystem(_context.Bus, _camera, _players, _context.Service);
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            _context.Dispose();
        }

        [Test]
        public void PlayerSpawned_FollowsAndSnapsToPlayer()
        {
            var player = _context.CreateEntityIn(_context.Load(_context.CreateLocation("Camp")), OriginType.Root);
            _players.Player = player;

            _context.Bus.Publish(new EntitySpawnedEvent(player));

            Assert.AreSame(player, _camera.Target);
            Assert.AreEqual(1, _camera.Snaps);
        }

        [Test]
        public void PlayerPlacedInLocation_TakesLocationBorderAndSnaps()
        {
            var camp = _context.Load(_context.CreateLocation("Camp"));
            var player = _context.CreateEntity(OriginType.Root);
            _players.Player = player;

            _context.Service.PlaceEntity(player, camp, new LocationPlacement(camp.Definition));

            Assert.IsNotNull(camp.CameraBorder);
            CollectionAssert.AreEqual(new[] { camp.CameraBorder }, _camera.Confiners);
            Assert.AreEqual(1, _camera.Snaps);
        }

        [Test]
        public void OtherEntitySpawned_LeavesCameraAlone()
        {
            var camp = _context.Load(_context.CreateLocation("Camp"));
            _players.Player = _context.CreateEntityIn(camp, OriginType.Root);

            _context.Bus.Publish(new EntitySpawnedEvent(_context.CreateEntityIn(camp, OriginType.SpawnSpot)));

            Assert.IsNull(_camera.Target);
            CollectionAssert.IsEmpty(_camera.Confiners);
            Assert.AreEqual(0, _camera.Snaps);
        }

        private sealed class FakeCameraService : ICameraService
        {
            public Entity Target { get; private set; }
            public List<Collider2D> Confiners { get; } = new();
            public int Snaps { get; private set; }

            public Camera Camera => null;

            public void Follow(Entity target)
            {
                Target = target;
            }

            public void ClearFollow()
            {
                Target = null;
            }

            public void SetConfiner(Collider2D bounds)
            {
                Confiners.Add(bounds);
            }

            public void SnapToTarget()
            {
                Snaps++;
            }
        }

        private sealed class FakePlayerProvider : IPlayerProvider
        {
            public IReadOnlyObservableData<EntryRef> ObservablePlayerId => null;
            public Entity Player { get; set; }

            public event Action PlayerChanging { add { } remove { } }
            public event Action PlayerChanged { add { } remove { } }
        }
    }
}
