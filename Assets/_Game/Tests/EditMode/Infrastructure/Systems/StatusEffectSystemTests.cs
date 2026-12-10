using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.StatusEffects;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Shared;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class StatusEffectSystemTests
    {
        private readonly List<Object> _createdObjects = new();

        private StatusEffectsConfig _config;
        private EntityRepository _entities;
        private StatusEffectSystem _system;
        private StatusEffectDefinition _timedBuff;

        [SetUp]
        public void SetUp()
        {
            var template = ScriptableObject.CreateInstance<StatusEffectsConfig>();
            ItemTestContext.SetAutoProperty(template, nameof(StatusEffectsConfig.TickRate), 1f);
            ItemTestContext.SetAutoProperty(template, nameof(StatusEffectsConfig.Categories), new[]
            {
                new StatusEffectCategoryConfig { StatusEffectCategory = StatusEffectCategory.Buff, MaxAmount = 2 },
            });
            _config = Object.Instantiate(template);
            _createdObjects.Add(template);
            _createdObjects.Add(_config);
            typeof(StatusEffectsConfig).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_config, null);

            _timedBuff = ScriptableObject.CreateInstance<StatusEffectDefinition>();
            ItemTestContext.SetAutoProperty(_timedBuff, nameof(StatusEffectDefinition.Category), StatusEffectCategory.Buff);
            ItemTestContext.SetAutoProperty(_timedBuff, nameof(StatusEffectDefinition.Behaviour), StatusEffectBehaviour.Duration);
            ItemTestContext.SetAutoProperty(_timedBuff, nameof(StatusEffectDefinition.Duration), 5f);
            _createdObjects.Add(_timedBuff);

            _entities = new EntityRepository();
            _system = new StatusEffectSystem(new GlobalEventBus(), _entities, _config);
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            foreach (var createdObject in _createdObjects)
            {
                Object.DestroyImmediate(createdObject);
            }

            _createdObjects.Clear();
        }

        [Test]
        public void Tick_ExpiredEffectsOnSeveralEntities_RemovesAll()
        {
            var first = CreateEntityWithExpiredEffect();
            var second = CreateEntityWithExpiredEffect();

            _system.Tick(0.1f);

            Assert.IsFalse(first.StatusEffects.HasStatusEffect(_timedBuff));
            Assert.IsFalse(second.StatusEffects.HasStatusEffect(_timedBuff));
        }

        [Test]
        public void Tick_EffectNotExpired_KeepsEffect()
        {
            var module = CreateEntity();
            module.StatusEffects.AddStatusEffect(_timedBuff);

            _system.Tick(0.1f);

            Assert.IsTrue(module.StatusEffects.HasStatusEffect(_timedBuff));
        }

        private StatusEffectModule CreateEntityWithExpiredEffect()
        {
            var module = CreateEntity();
            module.StatusEffects.AddStatusEffect(_timedBuff);
            var statusEffect = module.StatusEffects.GetStatusEffect(_timedBuff);
            var counter = (CooldownCounter)typeof(StatusEffect)
                .GetField("_cooldownCounter", BindingFlags.Instance | BindingFlags.NonPublic)
                .GetValue(statusEffect);
            counter.TimeSinceReset = 10f;
            return module;
        }

        private StatusEffectModule CreateEntity()
        {
            var entity = new Entity(null);
            var module = new StatusEffectModule(new StatusEffectsController(_config));
            entity.AddModule(module);
            _entities.Add(entity);
            return module;
        }
    }
}
