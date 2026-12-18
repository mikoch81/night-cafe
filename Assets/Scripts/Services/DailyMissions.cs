using System;
using System.Globalization;
using NightCafe.Core;

namespace NightCafe.Services
{
    public enum MissionKind
    {
        Cups,
        Streak,
        Score,
        Tips,
        Golden,
        Shoo,
        Repair,
        Level,
        Daily,
        Blackout
    }

    public readonly struct Mission
    {
        public readonly MissionKind Kind;
        public readonly int Target;

        public Mission(MissionKind kind, int target)
        {
            Kind = kind;
            Target = target;
        }

        /// <summary>Counted over the whole day; the rest are the best single shift.</summary>
        public bool AddsUp => Kind is MissionKind.Cups or MissionKind.Tips or MissionKind.Golden
            or MissionKind.Shoo or MissionKind.Repair or MissionKind.Daily or MissionKind.Blackout;
    }

    /// <summary>What one finished shift brings to the day's missions.</summary>
    public struct ShiftTally
    {
        public int cups, streak, score, tips, golden, shooed, repaired, level, blackouts;
        public bool daily;

        public readonly int Of(MissionKind kind) => kind switch
        {
            MissionKind.Cups => cups,
            MissionKind.Streak => streak,
            MissionKind.Score => score,
            MissionKind.Tips => tips,
            MissionKind.Golden => golden,
            MissionKind.Shoo => shooed,
            MissionKind.Repair => repaired,
            MissionKind.Level => level,
            MissionKind.Daily => daily ? 1 : 0,
            _ => blackouts
        };
    }

    /// <summary>
    /// 1.3.0: three small jobs a day, the same for every player (seeded by the UTC day, like the
    /// daily challenge): a warm-up, something from the café's life, and a stretch.
    /// </summary>
    public static class DailyMissions
    {
        public const int PerDay = 3;

        static readonly Mission[] WarmUp =
        {
            new(MissionKind.Cups, 40), new(MissionKind.Cups, 70), new(MissionKind.Streak, 15), new(MissionKind.Score, 60)
        };

        static readonly Mission[] CafeLife =
        {
            new(MissionKind.Tips, 3), new(MissionKind.Golden, 1), new(MissionKind.Shoo, 1), new(MissionKind.Repair, 1)
        };

        static readonly Mission[] Stretch =
        {
            new(MissionKind.Level, 5), new(MissionKind.Daily, 1), new(MissionKind.Streak, 30),
            new(MissionKind.Score, 120), new(MissionKind.Blackout, 1)
        };

        public static Mission[] For(string day)
        {
            var rng = new SeededRandom(DailyChallenge.Seed(day) ^ 0x5EED);
            return new[] { rng.UniformPick(WarmUp), rng.UniformPick(CafeLife), rng.UniformPick(Stretch) };
        }

        /// <summary>The mission's progress after a shift, never past its target.</summary>
        public static int Advance(in Mission mission, int progress, in ShiftTally shift)
        {
            int value = shift.Of(mission.Kind);
            return Math.Min(mission.Target, mission.AddsUp ? progress + value : Math.Max(progress, value));
        }

        /// <summary>The day streak once `today` has a finished mission: +1 after yesterday, else it starts over.</summary>
        public static int Streak(string lastDay, int streak, string today)
        {
            if (lastDay == today)
                return Math.Max(1, streak);

            return lastDay == Shift(today, -1) ? streak + 1 : 1;
        }

        /// <summary>The streak as the title shows it: gone once a whole day was skipped.</summary>
        public static int LiveStreak(string lastDay, int streak, string today) =>
            lastDay == today || lastDay == Shift(today, -1) ? streak : 0;

        static string Shift(string day, int days) =>
            DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date)
                ? DailyChallenge.Key(date.AddDays(days))
                : "";
    }
}
