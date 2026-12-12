using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Systems.GameAnalytics;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace Assets._Game.Tests.EditMode.Infrastructure.Systems
{
    public sealed class GameStatisticsServiceTests
    {
        private GameAnalyticsConfig _config;
        private string _statisticsFilePath;
        private GameStatisticsService _service;

        [SetUp]
        public void SetUp()
        {
            var fileName = $"statistics-test-{Guid.NewGuid():N}.json";
            _config = ScriptableObject.CreateInstance<GameAnalyticsConfig>();
            ItemTestContext.SetAutoProperty(_config, nameof(GameAnalyticsConfig.StatisticsPath), fileName);
            _statisticsFilePath = Path.Combine(Application.persistentDataPath, "Statistics", fileName);
            _service = new GameStatisticsService(_config);
        }

        [TearDown]
        public void TearDown()
        {
            File.Delete(_statisticsFilePath);
            UnityEngine.Object.DestroyImmediate(_config);
        }

        [Test]
        public void AddEntry_SameEntryTwice_CountsAndSumsValues()
        {
            _service.AddEntry(new StatisticsEntryStep(AnalyticsEntryType.DamageApply, "Forest", "Player", "Wolf", 5f));
            _service.AddEntry(new StatisticsEntryStep(AnalyticsEntryType.DamageApply, "Forest", "Player", "Wolf", 7f));

            var entry = GetEntries().Single();
            Assert.AreEqual(2, entry.Count);
            Assert.AreEqual(12d, entry.Total);
        }

        private IEnumerable<GameStatisticsService.StatisticsEntry> GetEntries()
        {
            var field = typeof(GameStatisticsService).GetField("_statistics", BindingFlags.Instance | BindingFlags.NonPublic);
            return ((Dictionary<int, GameStatisticsService.StatisticsEntry>)field.GetValue(_service)).Values;
        }
    }
}
