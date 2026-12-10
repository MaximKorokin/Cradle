using Assets._Game.Scripts.Shared;
using NUnit.Framework;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.TestTools;

namespace Assets._Game.Tests.EditMode.Shared
{
    public sealed class CooldownCounterTests
    {
        [Test]
        public void IsOver_NewCounter_IsTrue()
        {
            var counter = new CooldownCounter(10f);

            var isOver = counter.IsOver();

            Assert.IsTrue(isOver);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        public void IsOver_NonPositiveCooldownAfterReset_IsTrue(float cooldown)
        {
            var counter = new CooldownCounter(cooldown);
            counter.Reset();

            var isOver = counter.IsOver();

            Assert.IsTrue(isOver);
        }

        [Test]
        public void IsOver_RightAfterReset_IsFalse()
        {
            var counter = new CooldownCounter(10f);
            counter.Reset();

            var isOver = counter.IsOver();

            Assert.IsFalse(isOver);
        }

        [TestCase(9.5f, false)]
        [TestCase(10.5f, true)]
        public void IsOver_TimeSinceResetSet_ComparesWithCooldown(float timeSinceReset, bool expected)
        {
            var counter = new CooldownCounter(10f);
            counter.Reset();

            counter.TimeSinceReset = timeSinceReset;

            Assert.AreEqual(expected, counter.IsOver());
        }

        [Test]
        public void IsOver_DividerTwo_HalvesCooldown()
        {
            var counter = new CooldownCounter(10f) { CooldownDivider = 2f };
            counter.Reset();

            counter.TimeSinceReset = 5.5f;

            Assert.IsTrue(counter.IsOver());
        }

        [Test]
        public void CooldownDivider_Zero_LogsErrorAndKeepsValue()
        {
            var counter = new CooldownCounter(10f) { CooldownDivider = 4f };

            LogAssert.Expect(LogType.Error, new Regex("can't be 0"));
            counter.CooldownDivider = 0f;

            Assert.AreEqual(4f, counter.CooldownDivider);
        }

        [Test]
        public void TryReset_CooldownOver_ResetsAndReturnsTrue()
        {
            var counter = new CooldownCounter(10f);

            var first = counter.TryReset();
            var second = counter.TryReset();

            Assert.IsTrue(first);
            Assert.IsFalse(second);
        }
    }
}
