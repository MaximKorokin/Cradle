using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Game;
using Assets._Game.Scripts.Infrastructure.Systems;
using Assets._Game.Scripts.Infrastructure.Systems.GameAnalytics;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class LevelingSystemTests
    {
        private ExperienceTable _table;
        private LevelingConfig _config;
        private GlobalEventBus _bus;
        private LevelingSystem _system;
        private List<GameAnalyticsEvent> _analytics;

        [SetUp]
        public void SetUp()
        {
            _table = ScriptableObject.CreateInstance<ExperienceTable>();
            ItemTestContext.SetAutoProperty(_table, nameof(ExperienceTable.ExperienceToLevelUp), new long[] { 0, 1000, 2000, 3000 });
            _config = ScriptableObject.CreateInstance<LevelingConfig>();
            ItemTestContext.SetAutoProperty(_config, nameof(LevelingConfig.ExperienceTable), _table);
            ItemTestContext.SetAutoProperty(_config, nameof(LevelingConfig.KillExperienceMultiplier), 2f);
            ItemTestContext.SetAutoProperty(_config, nameof(LevelingConfig.QuestExperienceMultiplier), 3f);
            ItemTestContext.SetAutoProperty(_config, nameof(LevelingConfig.ExperienceBonusForUnderLeveling), 0.5f);
            _bus = new GlobalEventBus();
            _system = new LevelingSystem(_bus, new EntityRepository(), _config);
            _analytics = new List<GameAnalyticsEvent>();
            _bus.Subscribe<GameAnalyticsEvent>(_analytics.Add);
        }

        [TearDown]
        public void TearDown()
        {
            _system.Dispose();
            Object.DestroyImmediate(_config);
            Object.DestroyImmediate(_table);
        }

        [Test]
        public void AddExperienceRequest_Kill_AppliesKillMultiplierAndLevelBonus()
        {
            var target = CreateEntity(1, out var targetLeveling);
            var victim = CreateEntity(2, out _);

            _bus.Publish(new AddExperienceRequest(target, 10, ExperienceSource.Kill, victim));

            Assert.AreEqual(30, targetLeveling.Experience);
        }

        [Test]
        public void AddExperienceRequest_KillByVictimWithoutLevel_AppliesKillMultiplierOnly()
        {
            var target = CreateEntity(1, out var targetLeveling);

            _bus.Publish(new AddExperienceRequest(target, 10, ExperienceSource.Kill, new Entity(null)));

            Assert.AreEqual(20, targetLeveling.Experience);
        }

        [Test]
        public void AddExperienceRequest_Quest_AppliesQuestMultiplier()
        {
            var target = CreateEntity(1, out var targetLeveling);

            _bus.Publish(new AddExperienceRequest(target, 10, ExperienceSource.Quest));

            Assert.AreEqual(30, targetLeveling.Experience);
        }

        [Test]
        public void AddExperienceRequest_Granted_PublishesAnalyticsWithGrantedAmountAndSource()
        {
            var target = CreateEntity(1, out _);

            _bus.Publish(new AddExperienceRequest(target, 10, ExperienceSource.Quest));

            Assert.AreEqual(1, _analytics.Count);
            Assert.AreEqual(AnalyticsEntryType.ExperienceGain, _analytics[0].Type);
            Assert.AreEqual(target, _analytics[0].Target);
            Assert.AreEqual(30f, _analytics[0].Value);
            Assert.AreEqual(nameof(ExperienceSource.Quest), _analytics[0].Details);
        }

        [Test]
        public void AddExperienceRequest_TargetWithoutLevel_PublishesNothing()
        {
            _bus.Publish(new AddExperienceRequest(new Entity(null), 10, ExperienceSource.Quest));

            Assert.AreEqual(0, _analytics.Count);
        }

        private Entity CreateEntity(int level, out LevelingModule leveling)
        {
            leveling = new LevelingModule(level, _table);
            var entity = new Entity(null);
            entity.AddModule(leveling);
            return entity;
        }
    }
}
