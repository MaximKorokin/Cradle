using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Game.Scripts.MainMenu.Sections
{
    public sealed class SaveSlotWidget : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text _titleText;
        [SerializeField]
        private Button _playButton;
        [SerializeField]
        private Button _deleteButton;

        public event Action PlayButtonClicked;
        public event Action DeleteButtonClicked;

        private void Awake()
        {
            _playButton.onClick.AddListener(OnPlayButtonClicked);
            _deleteButton.onClick.AddListener(OnDeleteButtonClicked);
        }

        public void Render(string title, bool canDelete)
        {
            _titleText.text = title;
            _deleteButton.interactable = canDelete;
        }

        private void OnPlayButtonClicked()
        {
            PlayButtonClicked?.Invoke();
        }

        private void OnDeleteButtonClicked()
        {
            DeleteButtonClicked?.Invoke();
        }
    }
}
