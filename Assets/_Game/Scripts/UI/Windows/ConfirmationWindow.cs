using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Game.Scripts.UI.Windows
{
    public sealed class ConfirmationWindow : UIWindowBase
    {
        [SerializeField]
        private TMP_Text _titleText;
        [SerializeField]
        private TMP_Text _messageText;
        [SerializeField]
        private Button _confirmButton;
        [SerializeField]
        private Button _cancelButton;

        public event Action<bool> ConfirmationResult;

        public override void OnShow()
        {
            base.OnShow();

            _confirmButton.onClick.AddListener(OnConfirmButtonClicked);
            _cancelButton.onClick.AddListener(OnCancelButtonClicked);
        }

        public override void OnHide()
        {
            base.OnHide();

            _confirmButton.onClick.RemoveListener(OnConfirmButtonClicked);
            _cancelButton.onClick.RemoveListener(OnCancelButtonClicked);
        }

        public void Render(string title, string message, bool canConfirm)
        {
            _titleText.text = title;
            _messageText.text = message;
            _confirmButton.interactable = canConfirm;
        }

        private void OnConfirmButtonClicked()
        {
            ConfirmationResult?.Invoke(true);
        }

        private void OnCancelButtonClicked()
        {
            ConfirmationResult?.Invoke(false);
        }
    }
}
