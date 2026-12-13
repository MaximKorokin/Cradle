using System.Threading.Tasks;
using UnityEngine;

namespace Assets._Game.Scripts.Locations
{
    public interface ILocationSceneLoader
    {
        /// <summary>Loads the location scene with its content shifted to <paramref name="origin"/>. Throws when the scene cannot be used.</summary>
        Task<LocationInstance> LoadAsync(LocationDefinition definition, int slot, Vector2 origin);
        Task UnloadAsync(LocationInstance location);
    }
}
