using Assets._Game.Scripts.MainMenu.Sections;
using UnityEngine;
using VContainer;
using VContainer.Unity;

namespace Assets._Game.Scripts.MainMenu
{
    public sealed class MainMenuLifetimeScope : LifetimeScope
    {
        [SerializeField]
        private MainMenuView _mainMenuView;
        [SerializeField]
        private DialogPanel _dialogPanel;
        [SerializeField]
        private LoadSection _loadSection;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(_mainMenuView);
            builder.RegisterComponent(_dialogPanel);
            builder.RegisterEntryPoint<MainMenuController>();

            RegisterSections(builder);
        }

        private void RegisterSections(IContainerBuilder builder)
        {
            builder.RegisterComponent(_loadSection);
            builder.RegisterEntryPoint<LoadSectionController>();
        }
    }
}
