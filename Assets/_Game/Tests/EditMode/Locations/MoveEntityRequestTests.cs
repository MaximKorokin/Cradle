using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Infrastructure.Systems.Location;
using Assets._Game.Scripts.Locations;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Locations
{
    public sealed class MoveEntityRequestTests
    {
        private LocationTestContext _context;
        private LocationDefinition _camp;
        private LocationDefinition _meadows;
        private LocationEntranceDefinition _gate;
        private List<bool> _results;
        private List<EntityLocationChangedEvent> _locationChanges;

        [SetUp]
        public void SetUp()
        {
            _context = new LocationTestContext();
            _camp = _context.CreateLocation("Camp");
            _meadows = _context.CreateLocation("Meadows");
            _gate = _context.CreateEntrance("Gate");
            _context.Loader.SetEntrances(_meadows,
                (_context.CreateEntrance("Camp"), new Vector2(5f, 5f)),
                (_gate, new Vector2(7f, 1f)));
            _results = new List<bool>();
            _locationChanges = new List<EntityLocationChangedEvent>();
            _context.Bus.Subscribe<EntityLocationChangedEvent>(_locationChanges.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void Move_DestinationLoaded_PlacesAndReportsInsidePublish()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);
            _context.Load(_meadows);
            var repositions = SubscribeRepositions(entity);

            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows, _gate.Id), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { true }, _results);
            Assert.AreEqual(_meadows.Id, entity.GetModule<LocationModule>().CurrentLocationId);
            Assert.AreEqual(new Vector2(1007f, 1f), entity.GetModule<SpatialModule>().Position);
            Assert.AreEqual(1, repositions.Count);
            Assert.AreEqual(new Vector2(1007f, 1f), repositions[0].Position);
        }

        [Test]
        public void Move_DestinationNotLoaded_PlacesAndReportsAfterLoad()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);
            var repositions = SubscribeRepositions(entity);
            _locationChanges.Clear();
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows, _gate.Id), onCompleted: _results.Add));
            var resultsWhileLoading = _results.Count;
            var locationWhileLoading = entity.GetModule<LocationModule>().CurrentLocationId;
            _context.Loader.CompleteLoad(_meadows);

            Assert.AreEqual(0, resultsWhileLoading);
            Assert.AreEqual(_camp.Id, locationWhileLoading);
            CollectionAssert.AreEqual(new[] { true }, _results);
            Assert.AreEqual(_meadows.Id, entity.GetModule<LocationModule>().CurrentLocationId);
            Assert.AreEqual(1, repositions.Count);
            Assert.AreEqual(new Vector2(1007f, 1f), repositions[0].Position);
            Assert.AreEqual(1, _locationChanges.Count);
            Assert.AreEqual(_camp.Id, _locationChanges[0].FromLocationId);
            Assert.AreEqual(_meadows.Id, _locationChanges[0].ToLocationId);
        }

        [Test]
        public void Move_SameLocation_PlacesAtEntranceAndPublishesLocationChange()
        {
            var meadows = _context.Load(_meadows);
            var entity = _context.CreateEntity(OriginType.Root);
            _context.Service.PlaceEntity(entity, meadows, new LocationPlacement(_meadows, null, new Vector2(3f, 4f)));
            var repositions = SubscribeRepositions(entity);
            _locationChanges.Clear();

            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows, _gate.Id), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { true }, _results);
            Assert.AreEqual(1, _context.Loader.LoadCalls.Count);
            Assert.AreEqual(1, repositions.Count);
            Assert.AreEqual(new Vector2(7f, 1f), repositions[0].Position);
            Assert.AreEqual(1, _locationChanges.Count);
            Assert.AreEqual(_meadows.Id, _locationChanges[0].FromLocationId);
            Assert.AreEqual(_meadows.Id, _locationChanges[0].ToLocationId);
        }

        [Test]
        public void Move_NewBoundEntity_PlacesItWithoutReposition()
        {
            _context.Load(_camp);
            var entity = new Entity(null);
            entity.AddModule(new LocationModule());
            entity.AddModule(new SpatialModule());
            entity.AddModule(new OriginModule("spot", OriginType.SpawnSpot));
            var repositions = SubscribeRepositions(entity);

            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_camp, null, new Vector2(2f, 3f)), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { true }, _results);
            Assert.AreEqual(_camp.Id, entity.GetModule<LocationModule>().CurrentLocationId);
            Assert.AreEqual(new Vector2(2f, 3f), entity.GetModule<SpatialModule>().Position);
            CollectionAssert.IsEmpty(repositions);
        }

        [Test]
        public void Move_BoundEntityInRepositoryNotCreatedYet_PlacesIt()
        {
            _context.Load(_camp);
            var entity = new Entity(null);
            entity.AddModule(new LocationModule());
            entity.AddModule(new OriginModule("spot", OriginType.SpawnSpot));
            _context.Entities.Add(entity);

            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_camp), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { true }, _results);
            Assert.AreEqual(_camp.Id, entity.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Move_CreatedBoundEntity_LogsErrorAndKeepsLocation()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.SpawnSpot);

            LogAssert.Expect(LogType.Error, new Regex("is bound to its location"));
            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { false }, _results);
            Assert.AreEqual(_camp.Id, entity.GetModule<LocationModule>().CurrentLocationId);
            Assert.AreEqual(0, _context.Loader.LoadCalls.Count(c => c.Definition == _meadows));
        }

        [Test]
        public void Move_CreatedEntityWithoutOrigin_IsTreatedAsBound()
        {
            var entity = new Entity(null);
            entity.AddModule(new LocationModule());
            _context.Entities.Add(entity);
            entity.MarkCreated();

            LogAssert.Expect(LogType.Error, new Regex("is bound to its location"));
            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { false }, _results);
            Assert.IsNull(entity.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Move_LoadFails_LogsErrorAndKeepsEntityWhereItWas()
        {
            var camp = _context.Load(_camp);
            var entity = _context.CreateEntity(OriginType.Root);
            _context.Service.PlaceEntity(entity, camp, new LocationPlacement(_camp, null, new Vector2(2f, 3f)));
            _context.Loader.FailingLocations.Add(_meadows);

            LogAssert.Expect(LogType.Error, new Regex("cannot move to location 'Meadows' because the location failed to load: System.InvalidOperationException: Scene of 'Meadows' failed to load"));
            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { false }, _results);
            Assert.AreEqual(_camp.Id, entity.GetModule<LocationModule>().CurrentLocationId);
            Assert.AreEqual(new Vector2(2f, 3f), entity.GetModule<SpatialModule>().Position);
        }

        [Test]
        public void Move_EntityAlreadyMoving_WarnsAndReportsFailureForSecondRequest()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: _results.Add));
            LogAssert.Expect(LogType.Warning, new Regex("is already moving"));
            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: _results.Add));
            _context.Loader.CompleteLoad(_meadows);

            CollectionAssert.AreEqual(new[] { false, true }, _results);
            Assert.AreEqual(_meadows.Id, entity.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Move_AfterFinishedMove_MovesAgain()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);

            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: _results.Add));
            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_camp), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { true, true }, _results);
            Assert.AreEqual(_camp.Id, entity.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Move_EntityRemovedWhileLoading_ReportsFailureWithoutPlacingIt()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: _results.Add));
            _context.Entities.Remove(entity.Id);
            _context.Loader.CompleteLoad(_meadows);

            CollectionAssert.AreEqual(new[] { false }, _results);
            Assert.AreEqual(_camp.Id, entity.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Move_DestinationUnloadsRightAfterLoad_LogsErrorAndReportsFailure()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);
            _context.Loader.HoldLoads = true;
            _context.Bus.Subscribe<LocationLoadedEvent>(e => _context.Service.Tick(LocationTestContext.UnloadDelay));

            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: _results.Add));
            LogAssert.Expect(LogType.Error, new Regex("cannot move to location 'Meadows' because the location unloaded"));
            _context.Loader.CompleteLoad(_meadows);

            CollectionAssert.AreEqual(new[] { false }, _results);
            Assert.AreEqual(_camp.Id, entity.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Move_PrepareArrival_RunsAfterLoadRightBeforePlacing()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);
            var locationsWhenPreparing = new List<string>();
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new MoveEntityRequest(
                entity,
                new LocationPlacement(_meadows),
                () =>
                {
                    locationsWhenPreparing.Add(entity.GetModule<LocationModule>().CurrentLocationId);
                    return true;
                },
                _results.Add));
            var preparationsWhileLoading = locationsWhenPreparing.Count;
            _context.Loader.CompleteLoad(_meadows);

            Assert.AreEqual(0, preparationsWhileLoading);
            CollectionAssert.AreEqual(new[] { _camp.Id }, locationsWhenPreparing);
            CollectionAssert.AreEqual(new[] { true }, _results);
            Assert.AreEqual(_meadows.Id, entity.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Move_PrepareArrivalReturnsFalse_KeepsEntityAndReportsFailure()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);
            _context.Load(_meadows);
            _locationChanges.Clear();

            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), () => false, _results.Add));

            CollectionAssert.AreEqual(new[] { false }, _results);
            Assert.AreEqual(_camp.Id, entity.GetModule<LocationModule>().CurrentLocationId);
            CollectionAssert.IsEmpty(_locationChanges);
        }

        [Test]
        public void Move_PrepareArrivalThrows_LogsExceptionAndReportsFailure()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);

            LogAssert.Expect(LogType.Exception, new Regex("preparation failed"));
            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), () => throw new InvalidOperationException("preparation failed"), _results.Add));

            CollectionAssert.AreEqual(new[] { false }, _results);
            Assert.AreEqual(_camp.Id, entity.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Move_NewEntityCreatedInPrepareArrival_PlacesItWithoutReposition()
        {
            _context.Load(_camp);
            var entity = new Entity(null);
            entity.AddModule(new LocationModule());
            entity.AddModule(new SpatialModule());
            entity.AddModule(new OriginModule(string.Empty, OriginType.Root));
            var repositions = SubscribeRepositions(entity);

            _context.Bus.Publish(new MoveEntityRequest(
                entity,
                new LocationPlacement(_camp),
                () =>
                {
                    _context.Entities.Add(entity);
                    entity.MarkCreated();
                    return true;
                },
                _results.Add));

            CollectionAssert.AreEqual(new[] { true }, _results);
            Assert.AreEqual(_camp.Id, entity.GetModule<LocationModule>().CurrentLocationId);
            CollectionAssert.IsEmpty(repositions);
        }

        [Test]
        public void Move_PlacingThrowsBeforeEntityIsPlaced_LogsExceptionAndReportsFailure()
        {
            _context.Load(_camp);
            var entity = new Entity(null);
            entity.AddModule(new OriginModule(string.Empty, OriginType.Root));

            LogAssert.Expect(LogType.Exception, new Regex("Exception"));
            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_camp), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { false }, _results);
        }

        [Test]
        public void Move_LocationChangeListenerThrowsAfterLoad_LogsExceptionAndReportsArrival()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);
            _context.Bus.Subscribe<EntityLocationChangedEvent>(e => throw new InvalidOperationException("listener failed"));

            LogAssert.Expect(LogType.Exception, new Regex("listener failed"));
            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { true }, _results);
            Assert.AreEqual(_meadows.Id, entity.GetModule<LocationModule>().CurrentLocationId);
        }

        [Test]
        public void Move_LocationChangeListenerThrowsInLoadedDestination_LogsExceptionAndReportsArrival()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);
            _context.Load(_meadows);
            _context.Bus.Subscribe<EntityLocationChangedEvent>(e => throw new InvalidOperationException("listener failed"));

            LogAssert.Expect(LogType.Exception, new Regex("listener failed"));
            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: _results.Add));

            CollectionAssert.AreEqual(new[] { true }, _results);
        }

        [Test]
        public void Move_CallbackThrows_LogsExceptionAndKeepsEntityMoved()
        {
            var entity = _context.CreateEntityIn(_context.Load(_camp), OriginType.Root);

            LogAssert.Expect(LogType.Exception, new Regex("callback failed"));
            _context.Bus.Publish(new MoveEntityRequest(entity, new LocationPlacement(_meadows), onCompleted: moved => throw new InvalidOperationException("callback failed")));

            Assert.AreEqual(_meadows.Id, entity.GetModule<LocationModule>().CurrentLocationId);
        }

        private static List<EntityRepositionRequest> SubscribeRepositions(Entity entity)
        {
            var repositions = new List<EntityRepositionRequest>();
            entity.Subscribe<EntityRepositionRequest>(repositions.Add);
            return repositions;
        }
    }
}
