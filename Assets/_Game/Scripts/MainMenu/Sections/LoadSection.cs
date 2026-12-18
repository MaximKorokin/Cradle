using UnityEngine;

namespace Assets._Game.Scripts.MainMenu.Sections
{
    public sealed class LoadSection : MainMenuSectionBase
    {
        [SerializeField]
        private SaveSlotWidget _saveSlotWidgetTemplate;
        [SerializeField]
        private RectTransform _saveSlotWidgetsParent;

        public override MainMenuSectionId SectionId => MainMenuSectionId.Load;

        public SaveSlotWidget CreateSaveSlotWidget()
        {
            var saveSlotWidget = Instantiate(_saveSlotWidgetTemplate, _saveSlotWidgetsParent);
            saveSlotWidget.gameObject.SetActive(true);
            return saveSlotWidget;
        }
    }
}
