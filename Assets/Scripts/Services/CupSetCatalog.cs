using System.Collections.Generic;

namespace NightCafe.Services
{
    /// <summary>
    /// A set of cups. Each has its own sprites (cupset_&lt;id&gt;_&lt;slot&gt;.png, drawn by
    /// Editor/Setup.CupSets.cs): its own body in Mode A, its pattern on the order colours in Mode B.
    /// </summary>
    public readonly struct CupSet
    {
        public readonly string Id;
        public readonly string Name;
        /// <summary>Finished daily missions that earn it; 0 = its own rule (see CupSetCatalog.Earned).</summary>
        public readonly int Missions;

        public CupSet(string id, string name, int missions)
        {
            Id = id;
            Name = name;
            Missions = missions;
        }
    }

    /// <summary>1.3.0 rewards for the daily missions; shaped like SkinCatalog.</summary>
    public static class CupSetCatalog
    {
        public const string DefaultId = "classic";
        public const string WinterId = "winter";
        public const int WinterStreak = 3;

        static readonly CupSet[] Sets =
        {
            new(DefaultId, "CLASSIC", 0),
            new("porcelain", "PORCELAIN", 5),
            new("enamel", "ENAMEL", 15),
            new(WinterId, "WINTER", 0),
            new("gold", "GOLD", 30)
        };

        public static IReadOnlyList<CupSet> All => Sets;

        public static int IndexOf(string id)
        {
            for (int i = 0; i < Sets.Length; i++)
            {
                if (Sets[i].Id == id)
                    return i;
            }

            return -1;
        }

        /// <summary>The sets a player has earned by now; the winter one needs a three-day streak in winter.</summary>
        public static void Earned(int missionsDone, int dayStreak, bool winter, List<string> result)
        {
            result.Clear();
            foreach (CupSet set in Sets)
            {
                if (set.Missions > 0 ? missionsDone >= set.Missions : set.Id == WinterId && winter && dayStreak >= WinterStreak)
                    result.Add(set.Id);
            }
        }
    }
}
