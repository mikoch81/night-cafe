using System.Collections.Generic;
using NightCafe.Services;
using NUnit.Framework;

namespace NightCafe.Tests
{
    public sealed class DailyMissionTests
    {
        /// <summary>A shift that finishes any mission.</summary>
        static readonly ShiftTally Everything = new()
        {
            cups = 999, streak = 999, score = 999, tips = 99, golden = 9, shooed = 9, repaired = 9,
            level = 9, blackouts = 9, daily = true
        };

        [Test]
        public void TheDayPicksTheSameThreeForEveryone()
        {
            Mission[] a = DailyMissions.For("2026-12-18"), b = DailyMissions.For("2026-12-18");
            Assert.AreEqual(DailyMissions.PerDay, a.Length);
            for (int i = 0; i < a.Length; i++)
            {
                Assert.AreEqual(a[i].Kind, b[i].Kind);
                Assert.AreEqual(a[i].Target, b[i].Target);
                Assert.Greater(a[i].Target, 0);
            }

            var seen = new HashSet<string>();
            for (int day = 1; day <= 28; day++)
            {
                Mission[] m = DailyMissions.For($"2026-02-{day:00}");
                seen.Add($"{m[0].Kind}{m[0].Target}/{m[1].Kind}/{m[2].Kind}{m[2].Target}");
            }

            Assert.Greater(seen.Count, 5, "the days differ");
        }

        [Test]
        public void CountsAddUpAndBestsKeepTheBest()
        {
            var cups = new Mission(MissionKind.Cups, 40);
            Assert.AreEqual(25, DailyMissions.Advance(cups, 10, new ShiftTally { cups = 15 }));
            Assert.AreEqual(40, DailyMissions.Advance(cups, 30, new ShiftTally { cups = 15 }), "never past the target");

            var streak = new Mission(MissionKind.Streak, 15);
            Assert.AreEqual(12, DailyMissions.Advance(streak, 12, new ShiftTally { streak = 8 }));
            Assert.AreEqual(14, DailyMissions.Advance(streak, 12, new ShiftTally { streak = 14 }));
        }

        [Test]
        public void TheStreakGrowsDayByDayAndBreaksOnAGap()
        {
            Assert.AreEqual(1, DailyMissions.Streak("", 0, "2026-12-18"));
            Assert.AreEqual(3, DailyMissions.Streak("2026-12-31", 2, "2027-01-01"));
            Assert.AreEqual(2, DailyMissions.Streak("2026-12-18", 2, "2026-12-18"), "a second mission the same day");
            Assert.AreEqual(1, DailyMissions.Streak("2026-12-16", 5, "2026-12-18"));

            Assert.AreEqual(5, DailyMissions.LiveStreak("2026-12-17", 5, "2026-12-18"), "today is still open");
            Assert.AreEqual(0, DailyMissions.LiveStreak("2026-12-16", 5, "2026-12-18"));
        }

        [Test]
        public void AShiftFinishesMissionsOnceADay()
        {
            var profile = new ProfileService(new InMemoryProfileStore());
            var sets = new List<string>();

            Assert.AreEqual(3, profile.AdvanceMissions("2026-07-01", Everything, false, sets));
            Assert.AreEqual(0, profile.AdvanceMissions("2026-07-01", Everything, false, sets), "already done today");
            Assert.AreEqual(3, profile.MissionsDone);
            Assert.AreEqual(1, profile.DayStreak("2026-07-01"));
            CollectionAssert.IsEmpty(sets);

            Assert.AreEqual(0, profile.MissionProgress("2026-07-02", 0), "a new day starts from nothing");
            Assert.AreEqual(3, profile.AdvanceMissions("2026-07-02", Everything, false, sets));
            CollectionAssert.AreEqual(new[] { "porcelain" }, sets, "six missions pass the five porcelain asks");
            Assert.AreEqual(2, profile.DayStreak("2026-07-02"));
            Assert.AreEqual(0, profile.DayStreak("2026-07-04"), "a skipped day");
        }

        [Test]
        public void WinterCupsNeedAThreeDayStreakInWinter()
        {
            var profile = new ProfileService(new InMemoryProfileStore());
            var sets = new List<string>();
            profile.AdvanceMissions("2026-12-01", Everything, true, sets);
            profile.AdvanceMissions("2026-12-02", Everything, true, sets);
            Assert.IsFalse(profile.IsCupSetUnlocked(CupSetCatalog.WinterId));
            profile.AdvanceMissions("2026-12-03", Everything, true, sets);
            Assert.IsTrue(profile.IsCupSetUnlocked(CupSetCatalog.WinterId));

            var summer = new ProfileService(new InMemoryProfileStore());
            foreach (string day in new[] { "2026-07-01", "2026-07-02", "2026-07-03" })
                summer.AdvanceMissions(day, Everything, false, sets);
            Assert.IsFalse(summer.IsCupSetUnlocked(CupSetCatalog.WinterId));
        }

        [Test]
        public void CupSetsCycleThroughTheUnlockedOnes()
        {
            var profile = new ProfileService(new InMemoryProfileStore());
            Assert.AreEqual(CupSetCatalog.DefaultId, profile.SelectNextCupSet(), "nothing else yet");

            var sets = new List<string>();
            profile.AdvanceMissions("2026-07-01", Everything, false, sets);
            profile.AdvanceMissions("2026-07-02", Everything, false, sets);
            Assert.AreEqual("porcelain", profile.SelectNextCupSet());
            Assert.AreEqual(CupSetCatalog.DefaultId, profile.SelectNextCupSet());
            Assert.IsFalse(profile.AllCupSetsUnlocked);
        }

        [Test]
        public void TheCloudCopyBringsMissionsStreakAndCups()
        {
            var phone = new ProfileService(new InMemoryProfileStore());
            var sets = new List<string>();
            phone.AdvanceMissions("2026-07-01", Everything, false, sets);
            phone.AdvanceMissions("2026-07-02", Everything, false, sets);
            phone.RecordShift(10, 5, 2, tips: 4, golden: 1);

            var fresh = new ProfileService(new InMemoryProfileStore());
            Assert.IsTrue(fresh.Merge(phone.Json));
            Assert.AreEqual(6, fresh.MissionsDone);
            Assert.AreEqual(2, fresh.DayStreak("2026-07-02"));
            Assert.AreEqual(4, fresh.TipsCollected);
            Assert.AreEqual(1, fresh.GoldenCaught);
            Assert.IsTrue(fresh.IsCupSetUnlocked("porcelain"));
            Assert.AreEqual(0, fresh.AdvanceMissions("2026-07-02", Everything, false, sets), "today's are already done");
            Assert.IsFalse(fresh.Merge(phone.Json), "nothing new the second time");
        }

        [Test]
        public void AProfileFromBefore130StillLoads()
        {
            var profile = new ProfileService(new InMemoryProfileStore("{\"schemaVersion\":2,\"bestScores\":[120,0],\"shiftsPlayed\":7}"));
            Assert.AreEqual(0, profile.MissionsDone);
            Assert.AreEqual(CupSetCatalog.DefaultId, profile.SelectedCupSet);
            Assert.IsTrue(profile.ReviewDue("1.3.0"));
            profile.MarkReviewAsked("1.3.0");
            Assert.IsFalse(profile.ReviewDue("1.3.0"));
            Assert.IsTrue(profile.ReviewDue("1.4.0"), "once per version");
        }
    }
}
