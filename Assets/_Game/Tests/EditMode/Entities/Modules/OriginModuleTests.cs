using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.Infrastructure.Systems;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Entities.Modules
{
    public sealed class OriginModuleTests
    {
        [TestCase(OriginType.Root, false)]
        [TestCase(OriginType.None, true)]
        [TestCase(OriginType.Entity, true)]
        [TestCase(OriginType.SpawnSpot, true)]
        public void IsBoundToLocation_OriginType_MatchesBinding(OriginType originType, bool expectedBound)
        {
            var module = new OriginModule("origin", originType);

            Assert.AreEqual(expectedBound, module.IsBoundToLocation);
        }

        [Test]
        public void Constructor_WithSpawnSlot_KeepsSlot()
        {
            var module = new OriginModule("spot-1", OriginType.SpawnSpot, 2);

            Assert.AreEqual(2, module.SpawnSlot);
        }

        [Test]
        public void Constructor_WithoutSpawnSlot_HasNoSlot()
        {
            var module = new OriginModule("player", OriginType.Root);

            Assert.AreEqual(-1, module.SpawnSlot);
        }

        [Test]
        public void Apply_SavedOrigin_KeepsSpawnerOrigin()
        {
            var entity = new Entity(null);
            entity.AddModule(new OriginModule("spot-1", OriginType.SpawnSpot, 2));
            var save = new EntitySave { OriginSave = new OriginSave { OriginId = "old", OriginType = OriginType.Root } };

            new OriginModuleFactory().Apply(entity, save);

            var module = entity.GetModule<OriginModule>();
            Assert.AreEqual("spot-1", module.OriginId);
            Assert.AreEqual(OriginType.SpawnSpot, module.OriginType);
            Assert.AreEqual(2, module.SpawnSlot);
        }

        [Test]
        public void PreInitialize_SpawnSlotGiven_AddsOriginWithSlot()
        {
            var entity = new Entity(null);

            new OriginEntityPreInitializer("spot-1", OriginType.SpawnSpot, 1).PreInitialize(entity);

            var module = entity.GetModule<OriginModule>();
            Assert.AreEqual("spot-1", module.OriginId);
            Assert.AreEqual(1, module.SpawnSlot);
        }
    }
}
