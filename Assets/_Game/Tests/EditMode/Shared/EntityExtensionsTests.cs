using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Shared.Extensions;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Shared
{
    public sealed class EntityExtensionsTests
    {
        [Test]
        public void IsBoundToLocation_WithoutOriginModule_ReturnsTrue()
        {
            var entity = new Entity(null);

            Assert.IsTrue(entity.IsBoundToLocation());
        }

        [Test]
        public void IsBoundToLocation_RootOrigin_ReturnsFalse()
        {
            var entity = new Entity(null);
            entity.AddModule(new OriginModule("player", OriginType.Root));

            Assert.IsFalse(entity.IsBoundToLocation());
        }

        [Test]
        public void IsBoundToLocation_SpawnSpotOrigin_ReturnsTrue()
        {
            var entity = new Entity(null);
            entity.AddModule(new OriginModule("spot-1", OriginType.SpawnSpot));

            Assert.IsTrue(entity.IsBoundToLocation());
        }
    }
}
