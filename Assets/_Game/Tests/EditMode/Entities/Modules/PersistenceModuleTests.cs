using Assets._Game.Scripts.Entities.Modules;
using NUnit.Framework;
using System;

namespace Assets._Game.Tests.EditMode.Entities.Modules
{
    public sealed class PersistenceModuleTests
    {
        [Test]
        public void SetKey_NoKey_SetsKey()
        {
            var persistenceModule = new PersistenceModule();

            persistenceModule.SetKey("Player_0");

            Assert.IsTrue(persistenceModule.HasKey);
            Assert.AreEqual("Player_0", persistenceModule.PersistenceKey);
        }

        [Test]
        public void SetKey_KeyAlreadySet_ThrowsAndKeepsKey()
        {
            var persistenceModule = new PersistenceModule();
            persistenceModule.SetKey("Player_0");

            Assert.Throws<InvalidOperationException>(() => persistenceModule.SetKey("Player_1"));
            Assert.AreEqual("Player_0", persistenceModule.PersistenceKey);
        }
    }
}
