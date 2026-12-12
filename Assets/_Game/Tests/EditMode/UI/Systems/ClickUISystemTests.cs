using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.UI.Common;
using Assets._Game.Scripts.UI.Systems;
using Assets._Game.Scripts.UI.Systems.Click;
using Assets._Game.Scripts.UI.Windows;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.UI.Systems
{
    public sealed class ClickUISystemTests
    {
        private GlobalEventBus _bus;
        private ClickUISystem _system;
        private GameObject _target;
        private GameObject _background;
        private List<WindowToggleRequest> _toggleRequests;

        [SetUp]
        public void SetUp()
        {
            _bus = new GlobalEventBus();
            _toggleRequests = new List<WindowToggleRequest>();
            _bus.Subscribe<WindowToggleRequest>(_toggleRequests.Add);

            var argumentsProvider = new WindowControllerArgumentsProvider(new PlayerContext(null, new EntityRepository()));
            _system = new GameObject("Click system").AddComponent<ClickUISystem>();
            typeof(ClickUISystem)
                .GetMethod("Construct", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(_system, new object[] { _bus, new ClickHandlerService(_bus, argumentsProvider) });

            _target = new GameObject("Window bar button");
            var trigger = _target.AddComponent<WindowOpenTrigger>();
            ItemTestContext.SetField(trigger, "_windowId", WindowId.WindowBar);
            _background = new GameObject("Background");
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            Object.DestroyImmediate(_system.gameObject);
            Object.DestroyImmediate(_target);
            Object.DestroyImmediate(_background);
        }

        [Test]
        public void PointerUp_OnPressedTarget_TogglesWindow()
        {
            Press(_target);
            Release(_target);

            Assert.AreEqual(1, _toggleRequests.Count);
            Assert.AreEqual(WindowId.WindowBar, _toggleRequests[0].WindowId);
        }

        [Test]
        public void PointerUp_OnTargetPressedInEarlierClick_DoesNotToggleWindow()
        {
            Press(_target);
            Release(_background);

            Press(_background);
            Release(_target);

            Assert.AreEqual(0, _toggleRequests.Count);
        }

        private void Press(GameObject element)
        {
            _bus.Publish(new PointerDownEvent(new PointerContext(Vector2.zero, Vector2.zero, true, element)));
        }

        private void Release(GameObject element)
        {
            _bus.Publish(new PointerUpEvent(new PointerContext(Vector2.zero, Vector2.zero, false, element)));
        }
    }
}
