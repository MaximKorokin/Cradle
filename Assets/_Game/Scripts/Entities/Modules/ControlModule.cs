using Assets._Game.Scripts.Entities.Control;
using System.Collections.Generic;
using VContainer;

namespace Assets._Game.Scripts.Entities.Modules
{
    public sealed class ControlModule : EntityModuleBase
    {
        private readonly List<IControlProvider> _providers = new();
        private readonly Dictionary<string, IControlProvider> _providersByKey = new();
        private readonly List<string> _staleKeys = new();
        public IReadOnlyList<IControlProvider> Providers => _providers;

        public const int ControlMaskCount = 3;
        public readonly IControlProvider[] RawControlProviders = new IControlProvider[ControlMaskCount];
        public readonly IControlProvider[] UniqueControlProviders = new IControlProvider[ControlMaskCount];

        protected override void OnAttach()
        {
            foreach (var provider in _providers)
            {
                provider.Initialize(Entity);
            }
        }

        public void AddProvider(IControlProvider p)
        {
            if (Entity != null)
            {
                p.Initialize(Entity);
            }

            _providers.Add(p);
        }

        public void RemoveProvider(IControlProvider p)
        {
            if (_providers.Remove(p))
            {
                // A keyed provider removed directly (e.g. expired) must not leave its key behind
                ForgetKey(p);

                // Let the provider undo its effects (e.g. stun) when it is dropped early
                p.Reset();
            }
        }

        private void ForgetKey(IControlProvider p)
        {
            // One provider may be registered under several keys
            _staleKeys.Clear();
            foreach (var (key, provider) in _providersByKey)
            {
                if (provider == p)
                {
                    _staleKeys.Add(key);
                }
            }

            foreach (var key in _staleKeys)
            {
                _providersByKey.Remove(key);
            }
        }

        public void SetProvider(string key, IControlProvider provider)
        {
            RemoveProvider(key);

            if (provider == null) return;

            AddProvider(provider);
            _providersByKey.Add(key, provider);
        }

        public bool RemoveProvider(string key)
        {
            if (!_providersByKey.TryGetValue(key, out var provider))
                return false;

            _providersByKey.Remove(key);
            RemoveProvider(provider);
            return true;
        }

        public void ResetProviders()
        {
            for (int i = 0; i < Providers.Count; i++)
            {
                Providers[i].Reset();
            }
        }

        // Keyed providers come from status effects, which own their lifetime, so they keep running
        public void ResetUnkeyedProviders()
        {
            for (int i = 0; i < _providers.Count; i++)
            {
                if (!_providersByKey.ContainsValue(_providers[i]))
                {
                    _providers[i].Reset();
                }
            }
        }
    }

    public sealed class ControlModuleFactory : IEntityModuleFactory
    {
        private readonly IObjectResolver _resolver;

        public ControlModuleFactory(IObjectResolver resolver)
        {
            _resolver = resolver;
        }

        public EntityModuleBase Create(EntityDefinition entityDefinition)
        {
            if (!entityDefinition.TryGetModuleDefinition<ControlModuleDefinition>(out var controlModuleDefinition))
            {
                return null;
            }

            var controlModule = new ControlModule();
            if (controlModuleDefinition.ControlProvider != null)
            {
                controlModule.AddProvider(controlModuleDefinition.ControlProvider.CreateInstance(_resolver));
            }
            return controlModule;
        }
    }
}
