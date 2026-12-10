using Assets._Game.Scripts.Shared;
using Assets._Game.Scripts.UI.Core;
using Assets._Game.Scripts.UI.Windows.Controllers;
using Assets._Game.Scripts.UI.Windows.Modal;
using System;
using System.Collections.Generic;
using System.Linq;
using Unity.VisualScripting;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Assets._Game.Scripts.UI.Windows
{
    public class WindowManager
    {
        private readonly List<WindowStackEntry> _windowStack = new();

        private readonly RectTransform _windowsRoot;
        private readonly RectTransform _modalsRoot;
        private readonly WindowRegistry _registry;
        private readonly WindowWrapper _windowWrapperPrefab;
        private readonly ModalWrapper _modalWrapperPrefab;
        private readonly IObjectResolver _resolver;

        private readonly WindowSettings _defaultWindowSettings = new(true, true, false, null, true);

        public IReadOnlyCollection<WindowWrapperBase> ActiveWindows => _windowStack.Select(entry => entry.WrapperRoot).ToList();

        public WindowManager(
            UIRootReferences rootReferences,
            WindowRegistry registry,
            WindowWrapper windowWrapperPrefab,
            ModalWrapper modalWrapperPrefab,
            IObjectResolver resolver)
        {
            _windowsRoot = rootReferences.WindowsRoot;
            _modalsRoot = rootReferences.ModalsRoot;

            _registry = registry;
            _windowWrapperPrefab = windowWrapperPrefab;
            _modalWrapperPrefab = modalWrapperPrefab;
            _resolver = resolver;
        }

        /// <summary> Opens a window if it is not already open, otherwise closes it if it is a singleton window. If the window is not a singleton, it will open a new instance of the window. </summary>
        public WindowWrapperBase ToggleWindow(WindowId windowId, IWindowControllerArguments arguments, WindowSettings settings = default)
        {
            var definition = _registry.GetDefinition(windowId);
            var existingWindow = FindWindowStackEntry(windowId, arguments);
            if (existingWindow.Window != null && definition.Configuration.IsSingleton)
            {
                CloseWindowInternal(existingWindow);
                return null;
            }
            return InstantiateWindow(windowId, arguments, settings);
        }

        public WindowWrapperBase OpenWindow(WindowId windowId, IWindowControllerArguments arguments, WindowSettings settings = default)
        {
            return InstantiateWindow(windowId, arguments, settings);
        }

        private WindowWrapperBase InstantiateWindow(WindowId windowId, IWindowControllerArguments arguments, WindowSettings settings = default)
        {
            // find definition
            var definition = _registry.GetDefinition(windowId);

            // find existing window
            var entry = FindWindowStackEntry(windowId, arguments);
            if (definition.Configuration.IsSingleton && entry.HasData)
            {
                SLog.Warn($"Window {windowId} with arguments {arguments} is a singleton and is already open. Returning existing instance.");
                return entry.WrapperRoot;
            }

            // 1. Get controller type
            var controllerType = definition.ControllerType;

            // 2. Create window and controller
            var controller = (IWindowController)_resolver.Resolve(controllerType);
            var windowPrefab = _registry.GetPrefab(controller.WindowType);

            var window = _resolver.Instantiate(windowPrefab, _windowsRoot);

            // 3. Initialize
            controller.CloseRequested += () => OnControllerCloseRequested(controller);
            controller.Initialize(arguments);

            // 4. Bind
            controller.Bind(window);

            // 5. Wrap
            WindowWrapperBase wrapperPrefab = definition.Configuration.IsModal ? _modalWrapperPrefab : _windowWrapperPrefab;
            var wrapperParent = definition.Configuration.IsModal ? _modalsRoot : _windowsRoot;
            var wrapperRoot = _resolver.Instantiate(wrapperPrefab, wrapperParent);
            wrapperRoot.SetWindow(windowId, window);

            if (wrapperRoot is WindowWrapper windowWrapper)
            {
                var settingsToUse = settings.HasData
                    ? settings
                    : new(
                        _defaultWindowSettings.ShowHeader,
                        _defaultWindowSettings.ShowCloseButton,
                        _defaultWindowSettings.ShowHeaderText,
                        _defaultWindowSettings.HeaderText ?? windowPrefab.name,
                        _defaultWindowSettings.ShowContentBackground);
                windowWrapper.SetupWrapperHeader(settingsToUse);
            }

            // push window and controller to stack that will be used to destroy everything correctly
            _windowStack.Add(new(windowId, window, controller, arguments, wrapperRoot));

            // initialize window
            window.OnShow();

            // data could have been invalidated during initialization, before the window was tracked
            if (controller.IsCloseRequested)
            {
                OnControllerCloseRequested(controller);
                return null;
            }

            return wrapperRoot;
        }

        private void OnControllerCloseRequested(IWindowController controller)
        {
            var element = _windowStack.FirstOrDefault(e => e.Controller == controller);
            if (!element.HasData) return;

            CloseWindowInternal(element);
        }
        
        private WindowStackEntry FindWindowStackEntry(WindowId windowId, IWindowControllerArguments arguments)
            => _windowStack.FirstOrDefault(e => e.Id == windowId && Equals(e.Arguments, arguments));

        private void CloseWindowInternal(WindowStackEntry element)
        {
            _windowStack.Remove(element);

            element.Window.OnHide();

            if (element.WrapperRoot != null)
            {
                UnityEngine.Object.Destroy(element.WrapperRoot.gameObject);
            }
            else
            {
                UnityEngine.Object.Destroy(element.Window.gameObject);
            }
            element.Controller.Dispose();
        }

        public void CloseWindow(UIWindowBase window)
        {
            var element = _windowStack.FirstOrDefault(e => e.Window == window);
            if (!element.HasData)
            {
                SLog.Warn($"Trying to close window {window} wih name {window.name} that is not tracked inside WinowManager");
                return;
            }

            CloseWindowInternal(element);
        }

        public void MoveWindow(WindowWrapperBase window, Vector2 delta)
        {
            window.transform.position += (Vector3)delta;
        }

        public void SetWindowPosition(WindowWrapperBase window, Vector2 position)
        {
            window.transform.position = (Vector3)position;
        }

        public void SetTopWindow(WindowWrapperBase window)
        {
            window.transform.SetAsLastSibling();
        }

        private readonly struct WindowStackEntry
        {
            public readonly bool HasData;

            public readonly WindowId Id;
            public readonly UIWindowBase Window;
            public readonly IWindowController Controller;
            public readonly IWindowControllerArguments Arguments;
            public readonly WindowWrapperBase WrapperRoot;

            public WindowStackEntry(
                WindowId windowId,
                UIWindowBase window,
                IWindowController controller,
                IWindowControllerArguments arguments,
                WindowWrapperBase wrapperRoot)
            {
                HasData = true;

                Id = windowId;
                Window = window;
                Controller = controller;
                Arguments = arguments;
                WrapperRoot = wrapperRoot;
            }
        }
    }

    [Serializable]
    public struct WindowSettings
    {
        [field: SerializeField]
        [field: Tooltip("Will use default settings if set to False")]
        public bool HasData { get; private set; }

        [field: SerializeField]
        public bool ShowHeader { get; private set; }
        [field: SerializeField]
        public bool ShowContentBackground { get; private set; }
        [field: SerializeField]
        public bool ShowCloseButton { get; private set; }
        [field: SerializeField]
        public bool ShowHeaderText { get; private set; }
        [field: SerializeField]
        public string HeaderText { get; private set; }

        public WindowSettings(bool showHeader, bool showCloseButton, bool showHeaderText, string headerText, bool showContentBackground)
        {
            HasData = true;

            ShowHeader = showHeader;
            ShowContentBackground = showContentBackground;
            ShowCloseButton = showCloseButton;
            ShowHeaderText = showHeaderText;
            HeaderText = headerText;
        }
    }
}
