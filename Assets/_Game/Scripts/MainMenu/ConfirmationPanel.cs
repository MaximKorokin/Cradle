using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Game.Scripts.MainMenu
{
    public sealed class ConfirmationPanel : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text _titleText;
        [SerializeField]
        private TMP_Text _messageText;
        [SerializeField]
        private Button _yesButton;
        [SerializeField]
        private Button _noButton;

        private Action _onConfirmed;

        private void Awake()
        {
            _yesButton.onClick.AddListener(OnYesButtonClicked);
            _noButton.onClick.AddListener(OnNoButtonClicked);
        }

        public void Show(string title, string message, Action onConfirmed)
        {
            _titleText.text = title;
            _messageText.text = message;
            _onConfirmed = onConfirmed;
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
