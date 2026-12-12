using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Systems;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class EntityPreInitializerTests
    {
        [Test]
        public void PreInitialize_EntityWithPersistence_ReplacesKey()
        {
            var entity = new Entity(null);
            entity.AddModule(new PersistenceModule("Chest_0"));

            new PersistenceKeyEntityPreInitializer("camp/spot-1/chest/0").PreInitialize(entity);

            Assert.AreEqual("camp/spot-1/chest/0", entity.GetModule<PersistenceModule>().PersistenceKey);
        }

        [Test]
        public void PreInitialize_EntityWithoutPersistence_AddsNothing()
        {
            var entity = new Entity(null);

            new PersistenceKeyEntityPreInitializer("camp/spot-1/wolf/0").PreInitialize(entity);

            Assert.IsFalse(entity.HasModule<PersistenceModule>());
        }
    }
}
