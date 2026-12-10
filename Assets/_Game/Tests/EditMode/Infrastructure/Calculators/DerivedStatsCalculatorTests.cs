using Assets._Game.Scripts.Entities;
using Assets._Game.Scripts.Entities.Modules;
using Assets._Game.Scripts.Entities.Stats;
using Assets._Game.Scripts.Infrastructure.Calculators;
using NUnit.Framework;

namespace Assets._Game.Tests.EditMode.Infrastructure.Calculators
{
    public sealed class DerivedStatsCalculatorTests
    {
        private const float Tolerance = 0.0001f;

        private DerivedStatsCalculator _calculator;
        private Entity _entity;
        private StatModule _stats;

        [SetUp]
        public void SetUp()
        {
            _calculator = new DerivedStatsCalculator();
            _stats = new StatModule(new StatsController(
                new[]
                {
                    (StatId.SizeScale, 1.5f),
                    (StatId.Strength, 10f),
                    (StatId.Agility, 20f),
                    (StatId.PhysicalRangeMultiplier, 1f),
                    (StatId.PhysicalAttack, 5f),
                    (StatId.PhysicalAttackSpeed, 1f),
                    (StatId.MoveSpeed, 3f),
                },
                new StatRegulator()));
            _entity = new Entity(null);
            _entity.AddModule(_stats);
        }

        [Test]
        public void RecalculateDerivedStats_AppliesFormulas()
        {
            _calculator.RecalculateDerivedStats(_entity);

            Assert.AreEqual(1.5f, _stats.Stats.Get(StatId.PhysicalRangeMultiplier), Tolerance);
            Assert.AreEqual(25f, _stats.Stats.Get(StatId.PhysicalAttack), Tolerance);
            Assert.AreEqual(1.2f, _stats.Stats.Get(StatId.PhysicalAttackSpeed), Tolerance);
        }

        [Test]
        public void RecalculateDerivedStats_CalledTwice_DoesNotStackModifiers()
        {
            _calculator.RecalculateDerivedStats(_entity);
            _calculator.RecalculateDerivedStats(_entity);

            Assert.AreEqual(25f, _stats.Stats.Get(StatId.PhysicalAttack), Tolerance);
        }

        [Test]
        public void RecalculateDerivedStats_PrimaryStatChanged_UsesNewValue()
        {
            _calculator.RecalculateDerivedStats(_entity);
            _stats.SetBase(StatId.Strength, 20f);

            _calculator.RecalculateDerivedStats(_entity, new StatChangedEvent(StatId.Strength));

            Assert.AreEqual(45f, _stats.Stats.Get(StatId.PhysicalAttack), Tolerance);
        }

        [Test]
        public void RecalculateDerivedStats_NonPrimaryStatChanged_KeepsOldModifiers()
        {
            _calculator.RecalculateDerivedStats(_entity);
            _stats.SetBase(StatId.Strength, 20f);

            _calculator.RecalculateDerivedStats(_entity, new StatChangedEvent(StatId.MoveSpeed));

            Assert.AreEqual(25f, _stats.Stats.Get(StatId.PhysicalAttack), Tolerance);
        }
    }
}
