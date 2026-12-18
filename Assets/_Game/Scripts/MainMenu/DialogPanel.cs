using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Game.Scripts.MainMenu
{
    /// <summary>
    /// Modal panel of the main menu that asks for a confirmation or shows a message.
    /// </summary>
    public sealed class DialogPanel : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text _titleText;
        [SerializeField]
        private TMP_Text _messageText;
        [SerializeField]
        private Button _yesButton;
        [SerializeField]
        private TMP_Text _yesButtonText;
        [SerializeField]
        private Button _noButton;

        private Action _onConfirmed;

        private void Awake()
        {
            _yesButton.onClick.AddListener(OnYesButtonClicked);
            _noButton.onClick.AddListener(OnNoButtonClicked);
        }

        public void ShowConfirmation(string title, string message, Action onConfirmed)
        {
            Show(title, message, "Yes", true);
            _onConfirmed = onConfirmed;
        }

        public void ShowMessage(string title, string message)
        {
            Show(title, message, "OK", false);
        }

        private void Show(string title, string message, string yesButtonLabel, bool hasNoButton)
        {
            _titleText.text = title;
            _messageText.text = message;
            _yesButtonText.text = yesButtonLabel;
            _noButton.gameObject.SetActive(hasNoButton);
            _onConfirmed = null;
            gameObject.SetActive(true);
        }

        private void OnYesButtonClicked()
        {
            var onConfirmed = _onConfirmed;
            Hide();
            onConfirmed?.Invoke();
        }

        private void OnNoButtonClicked()
        {
            Hide();
        }

        private void Hide()
        {
            _onConfirmed = null;
            gameObject.SetActive(false);
        }
    }
}
