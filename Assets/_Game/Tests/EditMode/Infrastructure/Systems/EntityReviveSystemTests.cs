using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Locations;
using Assets._Game.Tests.EditMode.Items;
using Assets._Game.Tests.EditMode.Locations;
using NUnit.Framework;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class EntityReviveSystemTests
    {
        private LocationTestContext _context;
        private LocationCatalog _locations;
        private EntityReviveConfig _config;
        private LocationDefinition _shrine;
        private LocationDefinition _temple;
        private LocationDefinition _camp;
        private LocationDefinition _meadows;
        private LocationEntranceDefinition _meadowsGate;
        private EntityReviveSystem _system;
        private List<EntityRevivedEvent> _revived;

        [SetUp]
        public void SetUp()
        {
            _context = new LocationTestContext();
            _shrine = _context.CreateLocation("Shrine");
            _temple = _context.CreateLocation("Temple");
            _camp = _context.CreateLocation("Camp", _context.CreateTransition(_shrine, _context.CreateEntrance("ShrineAltar")));
            _meadows = _context.CreateLocation("Meadows");
            _meadowsGate = _context.CreateEntrance("MeadowsGate");
            _context.Loader.SetEntrances(_meadows, (_meadowsGate, new Vector2(7f, 1f)));
            _locations = TestLocationCatalog.Create(_shrine, _temple, _camp, _meadows);

            _config = _context.CreateObject<EntityReviveConfig>();
            ItemTestContext.SetAutoProperty(_config, nameof(EntityReviveConfig.HealthRestorePercentage), 0.5f);
            ItemTestContext.SetAutoProperty(_config, nameof(EntityReviveConfig.DefaultReviveLocationTransitionDefinition), _context.CreateTransition(_temple));

            _system = new EntityReviveSystem(_context.Bus, _context.Entities, _config, _locations);
            _revived = new List<EntityRevivedEvent>();
            _context.Bus.Subscribe<EntityRevivedEvent>(_revived.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            _context.Dispose();
        }

        [Test]
        public void ReviveAway_ModuleHasReviveLocation_MovesThereThenRevives()
        {
            var player = CreateDeadPlayerIn(_camp);
            player.GetModule<LocationModule>().SetReviveLocation(_meadows.Id, _meadowsGate.Id);

            _context.Bus.Publish(new EntityReviveRequest(player, false));

            AssertRevivedIn(player, _meadows);
            Assert.AreEqual(new Vector2(1007f, 1f), player.GetModule<SpatialModule>().Position);
        }

        [Test]
        public void ReviveAway_NoModuleReviveLocation_UsesLocationDefinitionRevive()
        {
            var player = CreateDeadPlayerIn(_camp);
            player.GetModule<LocationModule>().SetReviveLocation(string.Empty, string.Empty);

            _context.Bus.Publish(new EntityReviveRequest(player, false));

            AssertRevivedIn(player, _shrine);
        }

        [Test]
        public void ReviveAway_ModuleReviveLocationUnknown_WarnsAndUsesLocationDefinitionRevive()
        {
            var player = CreateDeadPlayerIn(_camp);
            player.GetModule<LocationModule>().SetReviveLocation("missing", null);

            LogAssert.Expect(LogType.Warning, new Regex("revive location 'missing'"));
            _context.Bus.Publish(new EntityReviveRequest(player, false));

            AssertRevivedIn(player, _shrine);
        }

        [Test]
        public void ReviveAway_LocationWithoutRevive_UsesConfigDefault()
        {
            var player = CreateDeadPlayerIn(_meadows);

            _context.Bus.Publish(new EntityReviveRequest(player, false));

            AssertRevivedIn(player, _temple);
        }

        [Test]
        public void ReviveAway_DestinationLoading_RevivesOnArrival()
        {
            var player = CreateDeadPlayerIn(_camp);
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new EntityReviveRequest(player, false));
            var revivedWhileLoading = _revived.Count;
            var deadWhileLoading = IsDead(player);
            _context.Loader.CompleteLoad(_shrine);

            Assert.AreEqual(0, revivedWhileLoading);
            Assert.IsTrue(deadWhileLoading);
            AssertRevivedIn(player, _shrine);
        }

        [Test]
        public void ReviveAway_EntityRemovedWhileDestinationLoads_DoesNotReviveIt()
        {
            var player = CreateDeadPlayerIn(_camp);
            _context.Loader.HoldLoads = true;

            _context.Bus.Publish(new EntityReviveRequest(player, false));
            _context.Entities.Remove(player.Id);
            _context.Loader.CompleteLoad(_shrine);

            CollectionAssert.IsEmpty(_revived);
            Assert.IsTrue(IsDead(player));
        }

        [Test]
        public void ReviveAway_LoadFails_RevivesInPlace()
        {
            var player = CreateDeadPlayerIn(_camp);
            _context.Loader.FailingLocations.Add(_shrine);

            LogAssert.Expect(LogType.Error, new Regex("Shrine"));
            _context.Bus.Publish(new EntityReviveRequest(player, false));

            AssertRevivedIn(player, _camp);
        }

        [Test]
        public void ReviveAway_NoDestinationAnywhere_RevivesInPlace()
        {
            ItemTestContext.SetAutoProperty(_config, nameof(EntityReviveConfig.DefaultReviveLocationTransitionDefinition), null);
            var player = CreateDeadPlayerIn(_meadows);

            LogAssert.Expect(LogType.Error, new Regex("no revive destination"));
            _context.Bus.Publish(new EntityReviveRequest(player, false));

            AssertRevivedIn(player, _meadows);
        }

        [Test]
        public void ReviveInPlace_Requested_StaysInLocation()
        {
            var player = CreateDeadPlayerIn(_camp);
            player.GetModule<LocationModule>().SetReviveLocation(_meadows.Id, _meadowsGate.Id);

            _context.Bus.Publish(new EntityReviveRequest(player, true));

            AssertRevivedIn(player, _camp);
            Assert.AreEqual(1, _context.Loader.LoadCalls.Count);
        }

        private Entity CreateDeadPlayerIn(LocationDefinition location)
        {
            var player = _context.CreateEntityIn(_context.Load(location), OriginType.Root);
            var health = new HealthModule();
            player.AddModule(new StatModule(new StatsController(new[] { (StatId.HpMax, 100f) }, new StatRegulator())));
            player.AddModule(health);
            player.AddModule(new AppearanceModule(null));
            var restrictions = new RestrictionStateModule();
            player.AddModule(restrictions);
            health.Initialize();
            restrictions.Add(RestrictionState.Dead);
            return player;
        }

        private static bool IsDead(Entity entity)
        {
            return entity.GetModule<RestrictionStateModule>().Has(RestrictionState.Dead);
        }

        private void AssertRevivedIn(Entity player, LocationDefinition location)
        {
            Assert.AreEqual(1, _revived.Count);
            Assert.AreSame(player, _revived[0].Entity);
            Assert.IsFalse(IsDead(player));
            Assert.AreEqual(location.Id, player.GetModule<LocationModule>().CurrentLocationId);
        }
    }
}
