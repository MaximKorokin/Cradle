using System;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Scripts.MainMenu.Sections
{
    public sealed class LoadSection : MainMenuSectionBase
    {
        [SerializeField]
        private SaveSlotWidget _saveSlotWidgetTemplate;
        [SerializeField]
        private RectTransform _saveSlotWidgetsParent;

        private readonly List<SaveSlotWidget> _saveSlotWidgets = new();

        public override MainMenuSectionId SectionId => MainMenuSectionId.Load;

        /// <summary>Raised with the index of the save slot widget.</summary>
        public event Action<int> PlayButtonClicked;
        /// <summary>Raised with the index of the save slot widget.</summary>
        public event Action<int> DeleteButtonClicked;

        public void CreateSaveSlotWidgets(int count)
        {
            for (int i = 0; i < count; i++)
            {
                var index = _saveSlotWidgets.Count;
                var saveSlotWidget = Instantiate(_saveSlotWidgetTemplate, _saveSlotWidgetsParent);
                saveSlotWidget.gameObject.SetActive(true);
                saveSlotWidget.PlayButtonClicked += () => PlayButtonClicked?.Invoke(index);
                saveSlotWidget.DeleteButtonClicked += () => DeleteButtonClicked?.Invoke(index);
                _saveSlotWidgets.Add(saveSlotWidget);
            }
        }

        public void RenderSaveSlotWidget(int index, string title, bool canDelete)
        {
            _saveSlotWidgets[index].Render(title, canDelete);
        }
    }
}
