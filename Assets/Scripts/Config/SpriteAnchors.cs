using System.Collections.Generic;
using UnityEngine;

namespace NightCafe.Config
{
    /// <summary>
    /// Normalised pivots per sprite file. The art is drawn on padded canvases, so a centred
    /// pivot puts every sprite off its mark - see the alpha bounds in the M2 plan.
    ///
    /// This is runtime (not editor) code on purpose: it keeps the two invariants below
    /// unit-testable, and getting them wrong is invisible in a still screenshot.
    /// </summary>
    public static class SpriteAnchors
    {
        /// <summary>
        /// Feet-and-body anchor shared by ALL four barista poses. It must be shared:
        /// barista_miss is only 183 px wide against barista_catch's 340, so per-sprite
        /// content centres would make the character jump sideways whenever the pose swaps.
        /// </summary>
        public static readonly Vector2 Barista = new(0.4352f, 0.1100f);

        /// <summary>
        /// Shared body anchor for both cat frames - the mop swings between frames
        /// (cat_a is 344 px wide, cat_b 400), the cat itself must not.
        /// </summary>
        public static readonly Vector2 Cat = new(0.3400f, 0.0446f);

        static readonly Dictionary<string, Vector2> Pivots = new()
        {
            { "barista_up", Barista },
            { "barista_down", Barista },
            { "barista_catch", Barista },
            { "barista_miss", Barista },
            { "cat_a", Cat },
            { "cat_b", Cat },
            { "cup", new Vector2(0.5000f, 0.6029f) },
            { "cup_broken", new Vector2(0.5000f, 0.5000f) },
            { "machine_head", new Vector2(0.4783f, 0.5476f) },
            { "stain", new Vector2(0.4375f, 0.3934f) }
        };

        /// <summary>
        /// The painted set (Assets/Art/screen_v3, GDD 5.2): every Miro pose is a differently
        /// trimmed cut-out, so each carries its own feet anchor (x = centre of the feet, measured
        /// from the alpha; y just above the trimmed bottom). The cat anchors sit on the paws and
        /// the body, not the mop; the machine's anchor is its spout, which the rail starts at.
        /// </summary>
        static readonly Dictionary<string, Vector2> PaintedPivots = new()
        {
            { "miro_up", new Vector2(0.3123f, 0.0100f) },
            { "miro_down", new Vector2(0.2535f, 0.0100f) }, // the sheet drew this pose facing left; cut with --flip down
            { "miro_catch", new Vector2(0.3431f, 0.0100f) },
            { "miro_miss", new Vector2(0.4509f, 0.0100f) },
            { "miro_wipe", new Vector2(0.3810f, 0.0100f) },
            { "miro_coin", new Vector2(0.3700f, 0.0100f) },   // 1.3.0, art/midjourney/24
            { "miro_cheer", new Vector2(0.4400f, 0.0100f) },
            { "miro_flinch", new Vector2(0.2200f, 0.0100f) }, // on the planted foot; the other leg kicks out behind
            { "tip_coin", new Vector2(0.5000f, 0.5000f) },
            { "sable_a", new Vector2(0.4300f, 0.0700f) },
            { "sable_b", new Vector2(0.4500f, 0.0700f) },
            { "sable_sleep_a", new Vector2(0.5000f, 0.0300f) }, // lies on the bar line: the trimmed bottom is the belly
            { "sable_sleep_b", new Vector2(0.5000f, 0.0300f) },
            { "machine_head", new Vector2(0.6200f, 0.3200f) },
            { "cup_espresso", new Vector2(0.5000f, 0.0300f) },
            { "cup_caramel", new Vector2(0.5000f, 0.0300f) },
            { "cup_latte", new Vector2(0.5000f, 0.0300f) },
            { "cup_decaf", new Vector2(0.5000f, 0.0300f) },
            { "cup_broken", new Vector2(0.5000f, 0.5000f) },
            { "stain", new Vector2(0.4375f, 0.3934f) },
            { "step", new Vector2(0.5000f, 0.9550f) },
            { "speech_tail", new Vector2(0.5670f, 0.8545f) }, // the middle of the join, 16 px under its top (tools/gen_bubble.py)
            // 1.1.0 cast (tools/finish_cast.py): feet from the alpha; Paprika lounges on his belly
            // (the tail hangs below it), his leap spins about its middle.
            { "miro_shoo_a", new Vector2(0.6377f, 0.0075f) },
            { "miro_shoo_b", new Vector2(0.2467f, 0.0083f) },
            { "paprika_trot_a", new Vector2(0.4757f, 0.0234f) },
            { "paprika_trot_b", new Vector2(0.4824f, 0.0229f) },
            { "paprika_lounge", new Vector2(0.5800f, 0.3621f) },
            { "paprika_leap", new Vector2(0.5000f, 0.5000f) },
            { "noir_walk_a", new Vector2(0.4842f, 0.0204f) },
            { "noir_walk_b", new Vector2(0.5052f, 0.0204f) },
            { "noir_bump", new Vector2(0.3330f, 0.0173f) },
            { "noir_rear", new Vector2(0.4484f, 0.0142f) },
            { "noir_tail_a", new Vector2(0.6491f, 0.0213f) },
            { "noir_tail_b", new Vector2(0.5755f, 0.0169f) },
            { "step_broken", new Vector2(0.5000f, 0.0400f) } // the pieces rest on the floor
        };

        /// <summary>Returns false for sprites that should keep a centred pivot.</summary>
        public static bool TryGet(string spriteName, out Vector2 pivot) =>
            Pivots.TryGetValue(spriteName, out pivot);

        public static bool TryGet(string spriteName, bool painted, out Vector2 pivot)
        {
            // 1.3.0 cup sets (cupset_<id>_<slot>) are repaints of the painted cups: the same foot.
            if (painted && spriteName.StartsWith("cupset_"))
                spriteName = "cup_latte";
            return painted ? PaintedPivots.TryGetValue(spriteName, out pivot) : Pivots.TryGetValue(spriteName, out pivot);
        }
    }
}
