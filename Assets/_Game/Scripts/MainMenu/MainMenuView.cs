using System;
using UnityEngine;
using UnityEngine.UI;

namespace Assets._Game.Scripts.MainMenu
{
    public enum MainMenuSectionId
    {
        Load,
    }

    /// <summary>
    /// Buttons on the left of the main menu and the section shown in the rest of the screen.
    /// </summary>
    public sealed class MainMenuView : MonoBehaviour
    {
        [SerializeField]
        private Button _continueButton;
        [SerializeField]
        private Button _loadButton;
        [SerializeField]
        private Button _quitButton;
        [SerializeField]
        private MainMenuSectionBase[] _sections;

        public event Action ContinueButtonClicked;
        public event Action LoadButtonClicked;
        public event Action QuitButtonClicked;

        private void Awake()
        {
            _continueButton.onClick.AddListener(OnContinueButtonClicked);
            _loadButton.onClick.AddListener(OnLoadButtonClicked);
            _quitButton.onClick.AddListener(OnQuitButtonClicked);
        }

        public void SetContinueInteractable(bool interactable)
        {
            _continueButton.interactable = interactable;
        }

        public void ShowSection(MainMenuSectionId sectionId)
        {
            for (int i = 0; i < _sections.Length; i++)
            {
                _sections[i].gameObject.SetActive(_sections[i].SectionId == sectionId);
            }
        }

        private void OnContinueButtonClicked()
        {
            ContinueButtonClicked?.Invoke();
        }

        private void OnLoadButtonClicked()
        {
            LoadButtonClicked?.Invoke();
        }

        private void OnQuitButtonClicked()
        {
            QuitButtonClicked?.Invoke();
        }
    }
}
