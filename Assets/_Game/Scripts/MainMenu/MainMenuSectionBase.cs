using UnityEngine;

namespace Assets._Game.Scripts.MainMenu
{
    public enum MainMenuSectionId
    {
        Load,
    }

    public abstract class MainMenuSectionBase : MonoBehaviour
    {
        public abstract MainMenuSectionId SectionId { get; }
    }
}
