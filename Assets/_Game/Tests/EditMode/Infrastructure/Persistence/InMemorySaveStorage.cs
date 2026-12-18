using Assets._Game.Scripts.Infrastructure.Persistence;
using System.Collections.Generic;

namespace Assets._Game.Tests.EditMode.Infrastructure.Persistence
{
    /// <summary>
    /// Storage that keeps saves in memory and, like PlayerPrefs, returns an empty string for a missing key.
    /// </summary>
    public sealed class InMemorySaveStorage : ISaveStorage
    {
        private readonly Dictionary<string, string> _values = new();

        public string LoadText(string key)
        {
            return _values.TryGetValue(key, out var value) ? value : "";
        }

        public void SaveText(string key, string value)
        {
            _values[key] = value;
        }

        public bool Exists(string key)
        {
            return _values.ContainsKey(key);
        }

        public void Delete(string key)
        {
            _values.Remove(key);
        }
    }
}
