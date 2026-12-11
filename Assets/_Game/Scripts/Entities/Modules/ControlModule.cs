using Assets._Game.Scripts.Entities.Control;
using System.Collections.Generic;
using VContainer;

namespace Assets._Game.Scripts.Entities.Modules
{
    public sealed class ControlModule : EntityModuleBase
    {
        public const int ControlMaskCount = 3;

        public readonly IControlProvider[] RawControlProviders = new IControlProvider[ControlMaskCount];
        public readonly IControlProvider[] UniqueControlProviders = new IControlProvider[ControlMaskCount];

        private readonly List<IControlProvider> _providers = new();
        private readonly Dictionary<string, IControlProvider> _providersByKey = new();
        private readonly List<string> _staleKeys = new();

        public IReadOnlyList<IControlProvider> Providers => _providers;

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
                ForgetKey(p);

                p.Reset();
            }
        }

        private void ForgetKey(IControlProvider p)
        {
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

            if (provider == null)
            {
                return;
            }

            AddProvider(provider);
            _providersByKey.Add(key, provider);
        }

        public bool RemoveProvider(string key)
        {
            if (!_providersByKey.TryGetValue(key, out var provider))
            {
                return false;
            }

            _providersByKey.Remove(key);
            RemoveProvider(provider);
            return true;
        }

        public void ResetProviders(bool resetKeyed = true, bool resetUnkeyed = true)
        {
            for (int i = 0; i < _providers.Count; i++)
            {
                var isKeyed = _providersByKey.ContainsValue(_providers[i]);
                if (isKeyed ? resetKeyed : resetUnkeyed)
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
