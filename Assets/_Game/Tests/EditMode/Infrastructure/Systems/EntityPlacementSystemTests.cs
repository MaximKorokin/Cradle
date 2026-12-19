using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class EntityPlacementSystemTests
    {
        private EntityPlacementSystem _system;
        private Entity _entity;
        private SpatialModule _spatial;

        [SetUp]
        public void SetUp()
        {
            var entities = new EntityRepository();
            _system = new EntityPlacementSystem(new GlobalEventBus(), entities);

            _entity = new Entity(null);
            _spatial = new SpatialModule();
            _entity.AddModule(_spatial);
            entities.Add(_entity);
            _entity.MarkCreated();
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
        }

        [Test]
        public void RepositionRequest_RequestsPositionAndPublishesRepositioned()
        {
            var requestedPositions = new List<Vector2>();
            var repositions = new List<EntityRepositionedEvent>();
            _spatial.SetPositionRequested += requestedPositions.Add;
            _entity.Subscribe<EntityRepositionedEvent>(repositions.Add);

            _entity.Publish(new EntityRepositionRequest(new Vector2(4f, 5f)));

            CollectionAssert.AreEqual(new[] { new Vector2(4f, 5f) }, requestedPositions);
            Assert.AreEqual(1, repositions.Count);
            Assert.AreEqual(new Vector2(4f, 5f), repositions[0].Position);
        }
    }
}
