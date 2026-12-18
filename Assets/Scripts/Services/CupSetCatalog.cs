using System.Collections.Generic;
using UnityEngine;

namespace NightCafe.Services
{
    /// <summary>
    /// A set of cups for Mode A (Mode B's colours are the orders, so it keeps its own). Drawn as
    /// one of the painted cups (BaseColour, an index into ScreenStyle.cupsByOrder) under a tint.
    /// </summary>
    public readonly struct CupSet
    {
        public readonly string Id;
        public readonly string Name;
        public readonly int BaseColour;
        public readonly Color Tint;
        /// <summary>Finished daily missions that earn it; 0 = its own rule (see CupSetCatalog.Earned).</summary>
        public readonly int Missions;

        public CupSet(string id, string name, int baseColour, Color tint, int missions)
        {
            Id = id;
            Name = name;
            BaseColour = baseColour;
            Tint = tint;
            Missions = missions;
        }
    }

    /// <summary>1.3.0 rewards for the daily missions; shaped like SkinCatalog.</summary>
    public static class CupSetCatalog
    {
        public const string DefaultId = "classic";
        public const string WinterId = "winter";
        public const int WinterStreak = 3;

        // The cream latte cup (index 2) takes a tint cleanly; the orange espresso one would muddy it.
        const int Cream = 2;

        static readonly CupSet[] Sets =
        {
            new(DefaultId, "CLASSIC", 0, Color.white, 0),
            new("porcelain", "PORCELAIN", Cream, new Color(0.93f, 0.97f, 1f), 5),
            new("enamel", "ENAMEL", Cream, new Color(0.45f, 0.66f, 0.90f), 15),
            new(WinterId, "WINTER", Cream, new Color(0.62f, 0.90f, 0.86f), 0),
            // Not gold: a golden cup has to stand out from the set.
            new("midnight", "MIDNIGHT", Cream, new Color(0.56f, 0.46f, 0.82f), 30)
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
