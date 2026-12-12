using Assets._Game.Scripts.Shared.Utils;

namespace Assets._Game.Scripts.Infrastructure.Storage
{
    public interface IEntry
    {
        public string Id { get; protected set; }

        public void GenerateId()
        {
            Id = IdUtils.GenerateId();
        }
    }
}
