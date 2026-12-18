using System;
using NightCafe.Services;
using NUnit.Framework;

namespace NightCafe.Tests
{
    public sealed class NightPhaseTests
    {
        [TestCase(1, NightPhase.Evening)]
        [TestCase(2, NightPhase.Evening)]
        [TestCase(3, NightPhase.Storm)]
        [TestCase(5, NightPhase.Storm)]
        [TestCase(6, NightPhase.DeepNight)]
        [TestCase(8, NightPhase.DeepNight)]
        [TestCase(9, NightPhase.Dawn)]
        [TestCase(30, NightPhase.Dawn)]
        public void TheNightMovesOnWithTheLevels(int level, NightPhase phase) =>
            Assert.AreEqual(phase, NightPhases.For(level));

        [Test]
        public void TheStormIsTheWettestAndDawnIsDry()
        {
            Assert.AreEqual(1f, NightPhases.Fall(NightPhase.Storm));
            Assert.AreEqual(0f, NightPhases.Fall(NightPhase.Dawn));
            Assert.AreEqual(0f, NightPhases.Tint(NightPhase.Evening).a, "the evening is the painting as it is");
        }

        [TestCase(12, 1, true)]
        [TestCase(2, 28, true)]
        [TestCase(3, 1, false)]
        [TestCase(11, 30, false)]
        [TestCase(7, 15, false)]
        public void WinterRunsFromDecemberToFebruary(int month, int day, bool winter) =>
            Assert.AreEqual(winter, NightPhases.IsWinter(new DateTime(2026, month, day)));
    }
}
