using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Locations;
using Assets._Game.Tests.EditMode.Locations;
using NUnit.Framework;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Entities.Modules
{
    public sealed class LocationModuleFactoryTests
    {
        private LocationTestContext _context;
        private LocationDefinition _meadows;
        private LocationModuleFactory _factory;

        [SetUp]
        public void SetUp()
        {
            _context = new LocationTestContext();
            _context.Load(_context.CreateLocation("Camp"));
            _meadows = _context.CreateLocation("Meadows");
            _factory = new LocationModuleFactory(_context.Service);
        }

        [TearDown]
        public void TearDown()
        {
            _context.Dispose();
        }

        [Test]
        public void Save_EntityInSlotOne_SavesLocalPosition()
        {
            var meadows = _context.Load(_meadows);
            var entity = _context.CreateEntity(OriginType.Root);
            _context.Service.PlaceEntity(entity, meadows, new LocationPlacement(_meadows, "gate", new Vector2(3f, 4f)));
            entity.GetModule<LocationModule>().SetReviveLocation("camp-id", "camp-gate");
            var save = new EntitySave();

            _factory.Save(entity, save);

            Assert.AreEqual(new Vector2(1003f, 4f), entity.GetModule<SpatialModule>().Position);
            Assert.AreEqual(new Vector2(3f, 4f), (Vector2)save.LocationSave.Position);
            Assert.AreEqual(_meadows.Id, save.LocationSave.LocationId);
            Assert.AreEqual("camp-id", save.LocationSave.ReviveLocationId);
            Assert.AreEqual("camp-gate", save.LocationSave.ReviveEntranceId);
        }

        [Test]
        public void Save_LocationNotLoaded_LogsWarningAndSavesWorldPosition()
        {
            var entity = _context.CreateEntity(OriginType.Root);
            entity.GetModule<LocationModule>().SetCurrentLocation("unloaded");
            entity.GetModule<SpatialModule>().SynchronizePosition(new Vector2(7f, 8f));
            var save = new EntitySave();

            LogAssert.Expect(LogType.Warning, new Regex("location 'unloaded' is not loaded"));
            _factory.Save(entity, save);

            Assert.AreEqual(new Vector2(7f, 8f), (Vector2)save.LocationSave.Position);
        }

        [Test]
        public void Apply_SaveWithReviveLocation_SetsReviveAndLeavesCurrentEmpty()
        {
            var entity = _context.CreateEntity(OriginType.Root);
            var save = new EntitySave
            {
                LocationSave = new LocationSave
                {
                    LocationId = _meadows.Id,
                    ReviveLocationId = "camp-id",
                    ReviveEntranceId = "camp-gate",
                },
            };

            _factory.Apply(entity, save);

            var locationModule = entity.GetModule<LocationModule>();
            Assert.AreEqual("camp-id", locationModule.ReviveLocationId);
            Assert.AreEqual("camp-gate", locationModule.ReviveLocationEntranceId);
            Assert.IsNull(locationModule.CurrentLocationId);
        }

        [Test]
        public void Apply_SaveWithoutLocation_LeavesReviveEmpty()
        {
            var entity = _context.CreateEntity(OriginType.Root);

            _factory.Apply(entity, new EntitySave());

            var locationModule = entity.GetModule<LocationModule>();
            Assert.IsNull(locationModule.ReviveLocationId);
            Assert.IsNull(locationModule.CurrentLocationId);
        }
    }
}
