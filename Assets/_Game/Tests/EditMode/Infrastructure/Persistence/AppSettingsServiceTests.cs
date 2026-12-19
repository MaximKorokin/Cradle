using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Scripts.UI.Windows;
using NUnit.Framework;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Persistence
{
    public sealed class AppSettingsServiceTests
    {
        private SaveRepository _repository;

        [SetUp]
        public void SetUp()
        {
            _repository = new SaveRepository(new InMemorySaveStorage(), new JsonSaveSerializer());
        }

        [Test]
        public void LoadWindow_NoSettings_ReturnsNull()
        {
            var service = new AppSettingsService(_repository);

            Assert.IsNull(service.LoadWindow(WindowId.Stats));
        }

        [Test]
        public void SaveWindow_ThenLoadWindowFromNewService_ReturnsPosition()
        {
            new AppSettingsService(_repository).SaveWindow(WindowId.Stats, new Vector2(3f, 4f));

            var service = new AppSettingsService(_repository);

            Assert.AreEqual(new Vector2(3f, 4f), service.LoadWindow(WindowId.Stats));
            Assert.IsNull(service.LoadWindow(WindowId.Equipment));
        }

        [Test]
        public void ResetWindowSaves_SavedPosition_ForgetsItInStorage()
        {
            var service = new AppSettingsService(_repository);
            service.SaveWindow(WindowId.Stats, new Vector2(3f, 4f));

            service.ResetWindowSaves();

            Assert.IsNull(service.LoadWindow(WindowId.Stats));
            Assert.IsNull(new AppSettingsService(_repository).LoadWindow(WindowId.Stats));
        }
    }
}
