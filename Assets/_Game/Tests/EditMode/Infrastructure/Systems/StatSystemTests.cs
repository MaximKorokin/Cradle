using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Entities.StatusEffects;
using Assets._Game.Scripts.Infrastructure.Calculators;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Items.ItemSets;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class StatSystemTests
    {
        private readonly List<Object> _createdObjects = new();

        private StatSystem _system;
        private StatModule _stats;
        private StatusEffectsController _statusEffects;
        private StatusEffectDefinition _chargedBuff;

        [SetUp]
        public void SetUp()
        {
            var statsConfig = CreateObject<StatsConfig>();
            ItemTestContext.SetAutoProperty(statsConfig, nameof(StatsConfig.TickRate), 1f);
            var levelingConfig = CreateObject<LevelingConfig>();
            var entities = new EntityRepository();
            _system = new StatSystem(new GlobalEventBus(), entities, new DerivedStatsCalculator(), statsConfig, levelingConfig, new ItemSetDefinitionCatalog());

            var statusEffectsConfig = CreateObject<StatusEffectsConfig>();
            ItemTestContext.SetAutoProperty(statusEffectsConfig, nameof(StatusEffectsConfig.Categories), new[]
            {
                new StatusEffectCategoryConfig { StatusEffectCategory = StatusEffectCategory.Buff, MaxAmount = 2 },
            });
            typeof(StatusEffectsConfig).GetMethod("OnValidate", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(statusEffectsConfig, null);

            _chargedBuff = CreateObject<StatusEffectDefinition>();
            ItemTestContext.SetAutoProperty(_chargedBuff, nameof(StatusEffectDefinition.Category), StatusEffectCategory.Buff);
            ItemTestContext.SetAutoProperty(_chargedBuff, nameof(StatusEffectDefinition.Behaviour), StatusEffectBehaviour.Charges);
            ItemTestContext.SetAutoProperty(_chargedBuff, nameof(StatusEffectDefinition.Charges), 3);
            ItemTestContext.SetAutoProperty(_chargedBuff, nameof(StatusEffectDefinition.StatModifiers), new[]
            {
                new StatModifier(StatId.PhysicalDefence, StatStage.Add, StatOperation.Add, 5f),
            });

            var entity = new Entity(null);
            _stats = new StatModule(new StatsController(new[]
            {
                (StatId.HpMax, 100f),
                (StatId.PhysicalDefence, 0f),
                (StatId.SizeScale, 1f),
                (StatId.Strength, 0f),
                (StatId.Agility, 0f),
                (StatId.PhysicalRangeMultiplier, 1f),
                (StatId.PhysicalAttack, 0f),
                (StatId.PhysicalAttackSpeed, 1f),
            }, new StatRegulator()));
            _statusEffects = new StatusEffectsController(statusEffectsConfig);
            entity.AddModule(new RestrictionStateModule());
            entity.AddModule(_stats);
            entity.AddModule(new HealthModule());
            entity.AddModule(new StatusEffectModule(_statusEffects));
            foreach (var module in entity.Modules)
            {
                module.Initialize();
            }

            entities.Add(entity);
            entity.MarkCreated();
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
        public void StatusEffectAdded_WithModifiers_AppliesModifiers()
        {
            _statusEffects.AddStatusEffect(_chargedBuff);

            Assert.AreEqual(5f, _stats.Stats.Get(StatId.PhysicalDefence));
        }

        [Test]
        public void StatusEffectChargeSpent_WithModifiers_KeepsModifiers()
        {
            _statusEffects.AddStatusEffect(_chargedBuff);

            _statusEffects.GetStatusEffect(_chargedBuff).SetCharges(2);

            Assert.AreEqual(5f, _stats.Stats.Get(StatId.PhysicalDefence));
        }

        [Test]
        public void StatusEffectRemoved_WithModifiers_RemovesModifiers()
        {
            _statusEffects.AddStatusEffect(_chargedBuff);

            _statusEffects.RemoveStatusEffect(_chargedBuff);

            Assert.AreEqual(0f, _stats.Stats.Get(StatId.PhysicalDefence));
        }

        private T CreateObject<T>() where T : ScriptableObject
        {
            var createdObject = ScriptableObject.CreateInstance<T>();
            _createdObjects.Add(createdObject);
            return createdObject;
        }
    }
}
