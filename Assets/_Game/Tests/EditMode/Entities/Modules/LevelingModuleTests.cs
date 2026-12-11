using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Infrastructure.Configs;
using Assets._Game.Scripts.Infrastructure.Persistence;
using Assets._Game.Tests.EditMode.Items;
using NUnit.Framework;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Entities.Modules
{
    public sealed class LevelingModuleTests
    {
        private const float Tolerance = 0.0001f;

        private ExperienceTable _table;
        private LevelingConfig _config;
        private LevelingModule _leveling;
        private List<LevelChangedEvent> _levelEvents;
        private List<ExperienceChangedEvent> _experienceEvents;

        [SetUp]
        public void SetUp()
        {
            _table = ScriptableObject.CreateInstance<ExperienceTable>();
            ItemTestContext.SetAutoProperty(_table, nameof(ExperienceTable.ExperienceToLevelUp), new long[] { 0, 100, 200, 300 });
            _leveling = CreateModule(1);
            _levelEvents = new List<LevelChangedEvent>();
            _experienceEvents = new List<ExperienceChangedEvent>();
            _leveling.LevelChanged += _levelEvents.Add;
            _leveling.ExperienceChanged += _experienceEvents.Add;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_table);
            if (_config != null)
            {
                Object.DestroyImmediate(_config);
            }
        }

        [Test]
        public void AddExperience_BelowThreshold_KeepsLevel()
        {
            _leveling.AddExperience(99);

            Assert.AreEqual(1, _leveling.Level);
            Assert.AreEqual(99, _leveling.Experience);
            Assert.AreEqual(0.99f, _leveling.GetNormalizedExperience(), Tolerance);
            Assert.AreEqual(0, _levelEvents.Count);
        }

        [Test]
        public void AddExperience_ExactlyThreshold_LevelsUpWithZeroExperience()
        {
            _leveling.AddExperience(100);

            Assert.AreEqual(2, _leveling.Level);
            Assert.AreEqual(0, _leveling.Experience);
            Assert.AreEqual(1, _levelEvents.Count);
            Assert.AreEqual(1, _levelEvents[0].OldLevel);
            Assert.AreEqual(2, _levelEvents[0].NewLevel);
        }

        [Test]
        public void AddExperience_EnoughForSeveralLevels_RaisesEventPerLevelAndKeepsRemainder()
        {
            _leveling.AddExperience(350);

            Assert.AreEqual(3, _leveling.Level);
            Assert.AreEqual(50, _leveling.Experience);
            Assert.AreEqual(2, _levelEvents.Count);
            Assert.AreEqual(2, _levelEvents[0].NewLevel);
            Assert.AreEqual(3, _levelEvents[1].NewLevel);
        }

        [Test]
        public void AddExperience_AtMaxLevel_AccumulatesWithoutLevelingUp()
        {
            _leveling.AddExperience(600);

            _leveling.AddExperience(1000);

            Assert.AreEqual(4, _leveling.Level);
            Assert.AreEqual(1000, _leveling.Experience);
            Assert.AreEqual(1f, _leveling.GetNormalizedExperience());
        }

        [TestCase(0)]
        [TestCase(-50)]
        public void AddExperience_NonPositive_DoesNothing(long amount)
        {
            _leveling.AddExperience(amount);

            Assert.AreEqual(0, _leveling.Experience);
            Assert.AreEqual(0, _experienceEvents.Count);
        }

        [Test]
        public void AddExperience_WithoutLevelUp_ReportsGain()
        {
            _leveling.AddExperience(40);

            Assert.AreEqual(1, _experienceEvents.Count);
            Assert.AreEqual(0, _experienceEvents[0].OldAmount);
            Assert.AreEqual(40, _experienceEvents[0].NewAmount);
        }

        [Test]
        public void AddExperience_LevelUp_PopupsShowOnlyTheGainedExperience()
        {
            // FloatingTextSystem shows NewAmount - OldAmount of every ExperienceChanged event as an "X XP" popup,
            // so a single gain must produce popups that add up to the gain and are never negative.
            _leveling.AddExperience(150);

            var shownGains = _experienceEvents.Select(experienceEvent => experienceEvent.NewAmount - experienceEvent.OldAmount).ToList();
            Assert.IsTrue(shownGains.All(gain => gain > 0));
            Assert.AreEqual(150L, shownGains.Sum());
        }

        [Test]
        public void SetLevel_WithExperience_RaisesNoExperiencePopup()
        {
            _leveling.AddExperience(50);
            _experienceEvents.Clear();

            _leveling.SetLevel(3);

            CollectionAssert.IsEmpty(_experienceEvents);
        }

        [Test]
        public void SetLevel_ValidLevel_SetsLevelAndResetsExperience()
        {
            _leveling.AddExperience(50);

            _leveling.SetLevel(3);

            Assert.AreEqual(3, _leveling.Level);
            Assert.AreEqual(0, _leveling.Experience);
        }

        [TestCase(0)]
        [TestCase(5)]
        public void SetLevel_OutOfRange_LogsErrorAndKeepsLevel(int level)
        {
            LogAssert.Expect(LogType.Error, new Regex("Level must be between"));

            _leveling.SetLevel(level);

            Assert.AreEqual(1, _leveling.Level);
        }

        [Test]
        public void Reset_AfterLevelUps_ReturnsToInitialLevel()
        {
            _leveling.AddExperience(350);

            _leveling.Reset();

            Assert.AreEqual(1, _leveling.Level);
            Assert.AreEqual(0, _leveling.Experience);
        }

        [Test]
        public void SaveAndApply_LeveledModule_RestoresLevelAndExperience()
        {
            var factory = new LevelingModuleFactory(CreateConfig());
            var source = new Entity(null);
            source.AddModule(_leveling);
            _leveling.AddExperience(250);
            var save = new EntitySave();
            factory.Save(source, save);
            var target = CreateModule(1);
            var targetEntity = new Entity(null);
            targetEntity.AddModule(target);

            factory.Apply(targetEntity, save);

            Assert.AreEqual(2, target.Level);
            Assert.AreEqual(150, target.Experience);
        }

        private LevelingModule CreateModule(int level)
        {
            return new LevelingModule(level, _table);
        }

        private LevelingConfig CreateConfig()
        {
            _config = ScriptableObject.CreateInstance<LevelingConfig>();
            ItemTestContext.SetAutoProperty(_config, nameof(LevelingConfig.ExperienceTable), _table);
            return _config;
        }
    }
}
