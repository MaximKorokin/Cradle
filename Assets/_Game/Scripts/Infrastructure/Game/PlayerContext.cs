using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Shared;
using System;

namespace Assets._Game.Scripts.Infrastructure.Game
{
    public interface IPlayerProvider
    {
        IReadOnlyObservableData<EntryRef> ObservablePlayerId { get; }
        Entity Player { get; }

        event Action PlayerChanging;
        event Action PlayerChanged;
    }

    public sealed class PlayerContext : IPlayerProvider, IDisposable
    {
        private readonly EntityRepository _entityRepository;

        private readonly ObservableData<EntryRef> _observablePlayerId = new(default);

        private IReadOnlyObservableData<EntryRef> _currentEntryObservable;

        public Entity Player { get; private set; }

        public IReadOnlyObservableData<EntryRef> ObservablePlayerId => _observablePlayerId;

        public event Action PlayerChanging;
        public event Action PlayerChanged;

        public PlayerContext(EntityRepository entityRepository)
        {
            _entityRepository = entityRepository;
        }

        public void SetPlayer(Entity player)
        {
            if (!_entityRepository.Contains(player.Id))
            {
                throw new InvalidOperationException($"Cannot set player {player.Id}: entity is not added to the repository");
            }

            PlayerChanging?.Invoke();

            Player = player;

            if (_currentEntryObservable != null)
            {
                _currentEntryObservable.ValueChanged -= OnCurrentEntryChanged;
            }
            _currentEntryObservable = _entityRepository.Observe(player.Id);
            _currentEntryObservable.ValueChanged += OnCurrentEntryChanged;
            OnCurrentEntryChanged(_currentEntryObservable.Value);

            PlayerChanged?.Invoke();
        }

        public void Dispose()
        {
            if (_currentEntryObservable != null)
            {
                _currentEntryObservable.ValueChanged -= OnCurrentEntryChanged;
                _currentEntryObservable = null;
            }
        }

        private void OnCurrentEntryChanged(EntryRef entryRef)
        {
            _observablePlayerId.SetData(entryRef);
        }
    }
}
