namespace Assets._Game.Scripts.Infrastructure.Persistence
{
    public sealed class SaveRepository
    {
        private readonly ISaveStorage _storage;
        private readonly ISaveSerializer _serializer;

        public SaveRepository(ISaveStorage storage, ISaveSerializer serializer)
        {
            _storage = storage;
            _serializer = serializer;
        }

        public void Save<T>(string key, T data)
        {
            var json = _serializer.Serialize(data);
            _storage.SaveText(key, json);
        }

        public T Load<T>(string key)
        {
            var json = _storage.LoadText(key);
            return _serializer.Deserialize<T>(json);
        }

        public bool Exists(string key)
        {
            return _storage.Exists(key);
        }

        public void Delete(string key)
        {
            _storage.Delete(key);
        }
    }
}
