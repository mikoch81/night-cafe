using System;
using UnityEngine;

namespace NightCafe.Services
{
    /// <summary>1.3.0: the night moves on with the levels, so the player sees how far the shift has come.</summary>
    public enum NightPhase
    {
        Evening,
        Storm,
        DeepNight,
        Dawn
    }

    public static class NightPhases
    {
        public static NightPhase For(int level) =>
            level >= 9 ? NightPhase.Dawn
            : level >= 6 ? NightPhase.DeepNight
            : level >= 3 ? NightPhase.Storm
            : NightPhase.Evening;

        /// <summary>Share of the rain drops (or snowflakes) on the glass, 0-1.</summary>
        public static float Fall(NightPhase phase) => phase switch
        {
            NightPhase.Evening => 0.4f,
            NightPhase.Storm => 1f,
            NightPhase.DeepNight => 0.25f,
            _ => 0f
        };

        /// <summary>The wash over the whole café; alpha is its strength.</summary>
        public static Color Tint(NightPhase phase) => phase switch
        {
            NightPhase.Storm => new Color(0.35f, 0.50f, 0.80f, 0.08f),
            NightPhase.DeepNight => new Color(0.05f, 0.05f, 0.15f, 0.14f),
            NightPhase.Dawn => new Color(1.00f, 0.62f, 0.45f, 0.10f),
            _ => new Color(0f, 0f, 0f, 0f)
        };

        /// <summary>Winter by the phone's calendar: snow instead of rain from December to February.</summary>
        public static bool IsWinter(DateTime local) => local.Month == 12 || local.Month <= 2;
    }
}
