using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Systems;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class EntityPreInitializerTests
    {
        [Test]
        public void PreInitialize_PersistentEntityWithoutKey_SetsKey()
        {
            var entity = new Entity(null);
            entity.AddModule(new PersistenceModule(null));

            new PersistenceKeyEntityPreInitializer("camp/spot-1/chest/0").PreInitialize(entity);

            Assert.AreEqual("camp/spot-1/chest/0", entity.GetModule<PersistenceModule>().PersistenceKey);
        }

        [Test]
        public void PreInitialize_PersistentEntityWithEmptyKey_SetsKey()
        {
            var entity = new Entity(null);
            entity.AddModule(new PersistenceModule(string.Empty));

            new PersistenceKeyEntityPreInitializer("camp/spot-1/chest/0").PreInitialize(entity);

            Assert.AreEqual("camp/spot-1/chest/0", entity.GetModule<PersistenceModule>().PersistenceKey);
        }

        [Test]
        public void PreInitialize_PersistentEntityWithKey_KeepsItsKey()
        {
            var entity = new Entity(null);
            entity.AddModule(new PersistenceModule("Player"));

            new PersistenceKeyEntityPreInitializer("Player_0").PreInitialize(entity);

            Assert.AreEqual("Player", entity.GetModule<PersistenceModule>().PersistenceKey);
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
