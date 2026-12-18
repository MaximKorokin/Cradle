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
        private ConfirmationPanel _confirmationPanel;
        [SerializeField]
        private LoadSection _loadSection;

        protected override void Configure(IContainerBuilder builder)
        {
            builder.RegisterComponent(_mainMenuView);
            builder.RegisterComponent(_confirmationPanel);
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
