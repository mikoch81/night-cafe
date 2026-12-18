using NightCafe.Config;
using NightCafe.Core;
using NightCafe.Services;
using NUnit.Framework;
using UnityEngine;

namespace NightCafe.Tests
{
    /// <summary>1.3.0: blackout, golden cup, tips.</summary>
    public sealed class Stage13EventTests
    {
        static ModeConfig Config() => ScriptableObject.CreateInstance<ModeConfig>();

        [Test]
        public void TheBlackoutWaitsForItsLevelAndComesBackAfterItsGap()
        {
            ModeConfig config = Config();
            var director = new ShiftEventDirector(config.Events, new SeededRandom(1));

            bool early = false;
            for (float t = 0f; t < 200f; t += 0.5f)
                early |= director.Tick(0.5f, config.blackoutFromLevel - 1, true, false) == ShiftEvent.Blackout;
            Assert.IsFalse(early, "not below its level");

            director.Reset();
            float first = -1f;
            for (float t = 0f; t < 200f && first < 0f; t += 0.5f)
            {
                // smallEventActive + frenzy level off: only the blackout clock is watched here
                if (director.Tick(0.5f, config.blackoutFromLevel, false, true) == ShiftEvent.Blackout)
                    first = t;
            }

            Assert.Less(first, 0f, "never during a rush hour");

            var solo = new ShiftEventDirector(new EventSettings(new[] { 1 }, 50, 99, 99, 99, 99, 14f, 0f, 14f, 10f, 60f, 75f,
                0f, 75f, 99, 6f, 2f, 10f, 12f, 0.45f, 2, 20f, 12f, 3f, 99, 20, 40, 80,
                blackoutFromLevel: 1, firstBlackoutDelay: 5f, blackoutSeconds: 8f, blackoutGap: 30f), new SeededRandom(1));
            float elapsed = 0f;
            while (solo.Tick(0.5f, 1, false, false) != ShiftEvent.Blackout)
                Assert.Less(elapsed += 0.5f, 6f);
            Assert.AreEqual(ShiftEvent.None, solo.Tick(100f, 1, false, false, blackoutActive: true), "nothing starts in the dark");
            solo.BlackoutEnded();
            elapsed = 0f;
            while (solo.Tick(0.5f, 1, false, false) != ShiftEvent.Blackout)
                Assert.Less(elapsed += 0.5f, 31f);
            Assert.Greater(elapsed, 28f);
        }

        [Test]
        public void AGoldenCupCountsForSeveralCatchesAndATipLeavesTheStreakAlone()
        {
            var score = new ScoreService(Config().Score);
            score.RegisterCatch();
            score.RegisterCatch(5);
            Assert.AreEqual(6, score.TotalScore);
            Assert.AreEqual(2, score.Combo);

            score.AddBonus(3);
            Assert.AreEqual(9, score.TotalScore);
            Assert.AreEqual(2, score.Combo);
        }

        [Test]
        public void NoGoldAtChanceZeroAndNoDiceUsed()
        {
            ModeConfig config = Config();
            var a = new SeededRandom(7);
            var b = new SeededRandom(7);
            var director = new SpawnDirector(config.Spawn, a);
            Assert.IsFalse(director.RollGolden(0f));
            Assert.AreEqual(b.NextInt(0, 1000), a.NextInt(0, 1000), "older levels roll exactly as before");
            Assert.IsTrue(director.RollGolden(1f));
        }

        [Test]
        public void ATipNeverLandsUnderMiroAndIsPickedUpByStandingThere()
        {
            var jar = new TipJar(5f, 5f, 6f, new SeededRandom(3));
            for (int round = 0; round < 40; round++)
            {
                int miro = round % 4;
                Assert.AreEqual(TipChange.None, jar.Tick(4.9f, miro));
                Assert.AreEqual(TipChange.Appeared, jar.Tick(0.2f, miro));
                Assert.AreNotEqual(miro, jar.Lane);
                Assert.AreEqual(TipChange.Collected, jar.Tick(0.1f, jar.Lane));
                Assert.AreEqual(-1, jar.Lane);
            }
        }

        [Test]
        public void AnUnclaimedTipIsTakenBack()
        {
            var jar = new TipJar(1f, 1f, 6f, new SeededRandom(3));
            Assert.AreEqual(TipChange.Appeared, jar.Tick(1.1f, 0));
            Assert.AreEqual(TipChange.None, jar.Tick(5.9f, 0));
            Assert.AreEqual(TipChange.Left, jar.Tick(0.2f, 0));
        }
    }
}
