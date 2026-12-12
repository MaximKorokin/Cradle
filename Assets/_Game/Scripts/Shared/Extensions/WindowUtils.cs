using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Shared.Utils;
using Assets._Game.Scripts.UI.Systems;
using Assets._Game.Scripts.UI.Windows;
using Assets._Game.Scripts.UI.Windows.Controllers;
using System;
using UnityEngine;

namespace Assets._Game.Scripts.Shared.Extensions
{
    public static class WindowUtils
    {
        public static void ShowAmountPicker(IGlobalEventBus globalEventBus, int minAmount, int maxAmount, Action<int> onAmountSelected)
        {
            globalEventBus.Publish(
                new WindowOpenRequest(
                    WindowId.AmountPicker,
                    new AmountPickerWindowControllerArguments(
                        minAmount,
                        maxAmount,
                        amount =>
                        {
                            onAmountSelected?.Invoke(amount);
                        }),
                    default,
                    ScreenUtils.ScreenCenter));
        }

        public static void ShowAmountPickerIfNeeded(IGlobalEventBus globalEventBus, int amount, int maxAmount, Action<int> onAmountSelected)
        {
            if (amount > 1)
            {
                ShowAmountPicker(globalEventBus, 1, maxAmount, onAmountSelected);
            }
            else
            {
                onAmountSelected?.Invoke(1);
            }
        }

        public static void ShowConfirmation(IGlobalEventBus globalEventBus, string title, string message, Action<bool> onDecision, bool canConfirm = true)
        {
            globalEventBus.Publish(
                new WindowOpenRequest(
                    WindowId.Confirmation,
                    new ConfirmationWindowControllerArguments(
                        title,
                        message,
                        confirmed =>
                        {
                            onDecision?.Invoke(confirmed);
                        },
                        canConfirm),
                    default,
                    ScreenUtils.ScreenCenter));
        }

        public static void ShowConfirmationOrAmountPicker(IGlobalEventBus globalEventBus, int amount, int maxAmount, string title, string message, Action<int> onAmountSelected)
        {
            if (amount == 1)
            {
                ShowConfirmation(globalEventBus, title, message, confirmed =>
                {
                    if (confirmed)
                    {
                        onAmountSelected?.Invoke(1);
                    }
                });
            }
            else
            {
                ShowAmountPicker(globalEventBus, 1, maxAmount, amount =>
                {
                    onAmountSelected?.Invoke(amount);
                });
            }
        }

        public static void ShowAmountPickerThenConfirmation(IGlobalEventBus globalEventBus, int amount, int maxAmount, string title, Func<int, string> messageBuilder, Action<int> onConfirmed, Func<int, bool> canConfirm = null)
        {
            ShowAmountPickerIfNeeded(globalEventBus, amount, maxAmount, selectedAmount =>
            {
                var message = messageBuilder(selectedAmount);
                var isConfirmable = canConfirm?.Invoke(selectedAmount) ?? true;
                ShowConfirmation(
                    globalEventBus,
                    title,
                    message,
                    confirmed =>
                    {
                        if (confirmed)
                        {
                            onConfirmed?.Invoke(selectedAmount);
                        }
                    },
                    isConfirmable);
            });
        }

        public static (WindowWrapperBase Window, Action closeAction) ShowWindowWithCloseAction(IGlobalEventBus globalEventBus, WindowId windowId, IWindowControllerArguments arguments, WindowSettings settings = default, Vector2? position = null)
        {
            WindowWrapperBase windowWrapperBase = null;

            void WindowCreationCallback(WindowWrapperBase createdWindowWrapper)
            {
                windowWrapperBase = createdWindowWrapper;
            }

            globalEventBus.Publish(new WindowOpenRequest(windowId, arguments, settings, position, WindowCreationCallback));

            return (windowWrapperBase, () => globalEventBus.Publish(new WindowCloseRequest(windowWrapperBase.Window)));
        }
    }
}
