using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.UI.Systems;
using System;

namespace Assets._Game.Scripts.UI.Windows.Controllers
{
    [Window(WindowId.Confirmation, IsModal = true, CanMove = false)]
    public sealed class ConfirmationWindowController : WindowControllerBase<ConfirmationWindow, ConfirmationWindowControllerArguments>
    {
        private readonly IGlobalEventBus _globalEventBus;

        public ConfirmationWindowController(
            IGlobalEventBus globalEventBus)
        {
            _globalEventBus = globalEventBus;
        }

        protected override void OnBind()
        {
            base.OnBind();

            Window.ConfirmationResult += OnConfirmationResult;
        }

        protected override void OnUnbind()
        {
            base.OnUnbind();

            Window.ConfirmationResult -= OnConfirmationResult;
        }

        protected override void Redraw()
        {
            Window.Render(Arguments.Title, Arguments.Message, Arguments.CanConfirm);
        }

        private void OnConfirmationResult(bool confirmed)
        {
            Arguments.OnDecisionCallback?.Invoke(confirmed);
            _globalEventBus.Publish(new WindowCloseRequest(Window));
        }
    }

    public readonly struct ConfirmationWindowControllerArguments : IWindowControllerArguments
    {
        public readonly string Title;
        public readonly string Message;
        public readonly Action<bool> OnDecisionCallback;
        public readonly bool CanConfirm;

        public ConfirmationWindowControllerArguments(string title, string message, Action<bool> onDecisionCallback, bool canConfirm = true)
        {
            Title = title;
            Message = message;
            OnDecisionCallback = onDecisionCallback;
            CanConfirm = canConfirm;
        }
    }
}
