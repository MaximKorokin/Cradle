using Assets._Game.Scripts.Entities.Stats;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Entities.Stats
{
    public sealed class StatsControllerTests
    {
        private const float Tolerance = 0.0001f;

        private readonly StatModifierSource _source = StatModifierSource.FromStatusEffect("buff");

        private StatsController _stats;
        private List<StatId> _changedStats;
        private int _changedCount;

        [SetUp]
        public void SetUp()
        {
            _stats = new StatsController(
                new[] { (StatId.HpMax, 100f), (StatId.MoveSpeed, 5f), (StatId.PhysicalCritChance, 0.1f) },
                new StatRegulator());
            _changedStats = new List<StatId>();
            _changedCount = 0;
            _stats.StatChanged += id => _changedStats.Add(id);
            _stats.Changed += () => _changedCount++;
        }

        [Test]
        public void Get_UnknownStat_Throws()
        {
            Assert.IsFalse(_stats.Has(StatId.Strength));
            Assert.Throws<KeyNotFoundException>(() => _stats.Get(StatId.Strength));
            Assert.Throws<KeyNotFoundException>(() => _stats.GetBase(StatId.Strength));
        }

        [Test]
        public void Enumerate_ReturnsBaseAndFinalValues()
        {
            _stats.AddModifiers(_source, new[] { CreateAdd(StatId.HpMax, 20f) });

            var hp = _stats.Enumerate().Single(entry => entry.Id == StatId.HpMax);

            Assert.AreEqual(100f, hp.Base, Tolerance);
            Assert.AreEqual(120f, hp.Final, Tolerance);
        }

        [Test]
        public void SetBase_NewValue_ChangesBaseAndRaisesEvents()
        {
            _stats.SetBase(StatId.HpMax, 150f);

            Assert.AreEqual(150f, _stats.GetBase(StatId.HpMax), Tolerance);
            CollectionAssert.AreEqual(new[] { StatId.HpMax }, _changedStats);
            Assert.AreEqual(1, _changedCount);
        }

        [Test]
        public void SetBase_SameValue_RaisesNothing()
        {
            _stats.SetBase(StatId.HpMax, 100f);

            CollectionAssert.IsEmpty(_changedStats);
        }

        [Test]
        public void SetBase_MissingStat_CreatesIt()
        {
            _stats.SetBase(StatId.Strength, 7f);

            Assert.IsTrue(_stats.Has(StatId.Strength));
            Assert.AreEqual(7f, _stats.Get(StatId.Strength), Tolerance);
        }

        [Test]
        public void SetBase_NegativeValueForNonNegativeStat_IsClampedToZero()
        {
            _stats.SetBase(StatId.MoveSpeed, -3f);

            Assert.AreEqual(0f, _stats.GetBase(StatId.MoveSpeed), Tolerance);
        }

        [Test]
        public void SetBase_ValueAboveFixedLimit_IsClampedToLimit()
        {
            _stats.SetBase(StatId.PhysicalCritChance, 2.5f);

            Assert.AreEqual(1f, _stats.GetBase(StatId.PhysicalCritChance), Tolerance);
        }

        [Test]
        public void SetBase_StatWithoutRestrictions_AllowsNegativeValues()
        {
            _stats.SetBase(StatId.PhysicalDefence, -4f);

            Assert.AreEqual(-4f, _stats.GetBase(StatId.PhysicalDefence), Tolerance);
        }

        [Test]

        [Ignore("Known bug: SetBase compares the value before regulation and raises a change for a no-op")]
        public void SetBase_RegulatedToCurrentValue_RaisesNothing()
        {
            _stats.SetBase(StatId.MoveSpeed, 0f);
            _changedStats.Clear();

            _stats.SetBase(StatId.MoveSpeed, -3f);

            CollectionAssert.IsEmpty(_changedStats);
        }

        [Test]
        public void Get_NonNegativeStatWithNegativeModifiers_IsNotNegative()
        {
            _stats.AddModifiers(_source, new[] { CreateAdd(StatId.MoveSpeed, -10f) });

            Assert.GreaterOrEqual(_stats.Get(StatId.MoveSpeed), 0f);
        }

        [Test]
        public void Get_LimitedStatWithModifiers_DoesNotExceedLimit()
        {
            _stats.AddModifiers(_source, new[] { CreateAdd(StatId.PhysicalCritChance, 2f) });

            Assert.LessOrEqual(_stats.Get(StatId.PhysicalCritChance), 1f);
        }

        [Test]
        public void Enumerate_LimitedStatWithModifiers_ReportsLimitedFinalValue()
        {
            _stats.AddModifiers(_source, new[] { CreateAdd(StatId.PhysicalCritChance, 2f) });

            var final = _stats.Enumerate().First(entry => entry.Id == StatId.PhysicalCritChance).Final;

            Assert.LessOrEqual(final, 1f);
        }

        [Test]
        public void AddModifiers_RaisesEventPerModifier()
        {
            _stats.AddModifiers(_source, new[] { CreateAdd(StatId.HpMax, 10f), CreateAdd(StatId.MoveSpeed, 1f) });

            CollectionAssert.AreEqual(new[] { StatId.HpMax, StatId.MoveSpeed }, _changedStats);
            Assert.AreEqual(110f, _stats.Get(StatId.HpMax), Tolerance);
            Assert.AreEqual(6f, _stats.Get(StatId.MoveSpeed), Tolerance);
        }

        [Test]
        public void AddModifiers_MissingStat_CreatesItFromZero()
        {
            _stats.AddModifiers(_source, new[] { CreateAdd(StatId.Agility, 3f) });

            Assert.IsTrue(_stats.Has(StatId.Agility));
            Assert.AreEqual(3f, _stats.Get(StatId.Agility), Tolerance);
        }

        [Test]
        public void RemoveModifiers_RemovesSourceAndRaisesEventsOnlyForAffectedStats()
        {
            var otherSource = StatModifierSource.FromStatusEffect("other");
            _stats.AddModifiers(_source, new[] { CreateAdd(StatId.HpMax, 10f) });
            _stats.AddModifiers(otherSource, new[] { CreateAdd(StatId.MoveSpeed, 2f) });
            _changedStats.Clear();

            _stats.RemoveModifiers(_source);

            CollectionAssert.AreEqual(new[] { StatId.HpMax }, _changedStats);
            Assert.AreEqual(100f, _stats.Get(StatId.HpMax), Tolerance);
            Assert.AreEqual(7f, _stats.Get(StatId.MoveSpeed), Tolerance);
        }

        [Test]
        public void RemoveModifiers_UnknownSource_RaisesNothing()
        {
            _stats.RemoveModifiers(StatModifierSource.Level);

            CollectionAssert.IsEmpty(_changedStats);
        }

        [Test]
        public void ContainsModifier_ReportsAddedModifiers()
        {
            var modifier = CreateAdd(StatId.HpMax, 10f);
            _stats.AddModifiers(_source, new[] { modifier });

            Assert.IsTrue(_stats.ContainsModifier(_source, modifier));
            Assert.IsFalse(_stats.ContainsModifier(StatModifierSource.Level, modifier));
            Assert.IsFalse(_stats.ContainsModifier(_source, CreateAdd(StatId.HpMax, 11f)));
        }

        [Test]

        [Ignore("Known bug: ContainsModifier creates a missing stat as a side effect")]
        public void ContainsModifier_MissingStat_DoesNotCreateStat()
        {
            _stats.ContainsModifier(_source, CreateAdd(StatId.Strength, 1f));

            Assert.IsFalse(_stats.Has(StatId.Strength));
        }

        [Test]
        public void BeginTransaction_DefersAndDeduplicatesEvents()
        {
            using (_stats.BeginTransaction())
            {
                _stats.SetBase(StatId.HpMax, 120f);
                _stats.SetBase(StatId.HpMax, 130f);
                _stats.SetBase(StatId.MoveSpeed, 6f);

                CollectionAssert.IsEmpty(_changedStats);
            }

            CollectionAssert.AreEqual(new[] { StatId.HpMax, StatId.MoveSpeed }, _changedStats);
            Assert.AreEqual(2, _changedCount);
        }

        [Test]
        public void BeginTransaction_Nested_RaisesEventsWhenOuterEnds()
        {
            var outer = _stats.BeginTransaction();
            using (_stats.BeginTransaction())
            {
                _stats.SetBase(StatId.HpMax, 120f);
            }

            CollectionAssert.IsEmpty(_changedStats);

            outer.Dispose();

            CollectionAssert.AreEqual(new[] { StatId.HpMax }, _changedStats);
        }

        [Test]
        public void BeginTransaction_DisposedTwice_DoesNotBreakNextTransaction()
        {
            var transaction = _stats.BeginTransaction();
            transaction.Dispose();
            transaction.Dispose();

            _stats.SetBase(StatId.HpMax, 120f);

            CollectionAssert.AreEqual(new[] { StatId.HpMax }, _changedStats);
        }

        [Test]
        public void BeginTransaction_HandlerThrows_OtherStatsStillNotified()
        {
            _stats.StatChanged += id =>
            {
                if (id == StatId.HpMax)
                {
                    throw new InvalidOperationException("handler failure");
                }
            };
            LogAssert.Expect(LogType.Exception, new Regex("handler failure"));

            using (_stats.BeginTransaction())
            {
                _stats.SetBase(StatId.HpMax, 120f);
                _stats.SetBase(StatId.MoveSpeed, 6f);
            }

            CollectionAssert.Contains(_changedStats, StatId.MoveSpeed);
        }

        [Test]
        public void Regulator_AllNotGreaterThanParametersAreValid()
        {
            Assert.DoesNotThrow(() => new StatRegulator());
        }

        private static StatModifier CreateAdd(StatId statId, float value)
        {
            return new StatModifier(statId, StatStage.Add, StatOperation.Add, value);
        }
    }
}
