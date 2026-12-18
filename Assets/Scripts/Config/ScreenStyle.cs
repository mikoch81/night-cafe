using TMPro;
using UnityEngine;

namespace NightCafe.Config
{
    /// <summary>
    /// Everything the LCD scene looks like, as one asset (GDD 5.2): the painted diorama.
    /// Geometry, timing and rules live elsewhere; the style only says which sprite, colour
    /// and font goes where. (The segmented RETRO look was dropped after the closed test.)
    /// Built by the scene setup, never edited by hand.
    /// </summary>
    [CreateAssetMenu(menuName = "NightCafe/Screen Style", fileName = "ScreenStyle")]
    public sealed class ScreenStyle : ScriptableObject
    {
        public string id = "art";
        public string label = "ART";

        [Tooltip("Set by the setup when every sprite the style needs exists; missing slots fall back to the vector sprites.")]
        public bool complete;

        [Header("Scene")]
        public Sprite background;
        [Tooltip("ART only: a straight counter plank laid along each rail segment (start-bend, bend-end).")]
        public Sprite plank;
        [Tooltip("Plank thickness across the rail, in LCD units.")]
        public float plankHeight = 0.5f;
        [Tooltip("Shift of the plank from the rail line, so the cups rest on its top face rather than through its middle.")]
        public Vector2 plankOffset;
        public Sprite machineHead;
        [Tooltip("ART only: the footstool drawn under the upper barista slots, so Miro is not standing in the air.")]
        public Sprite step;
        [Tooltip("Added to the LaneConfig barista slots: the painted Miro's tray sits at a different height above his feet than the LCD one's.")]
        public Vector2 baristaOffset;
        [Tooltip("ART only: a board behind the score, so the digits do not fight the neon painted into the background.")]
        public Sprite scoreBoard;

        [Header("Motion (presentation only; the logical slot changes instantly, GDD 4)")]
        [Tooltip("Seconds the barista sprite takes to hop to a new slot; 0 = the LCD teleport.")]
        public float moveSeconds = 0f;
        [Tooltip("How high the cat bobs while walking, in LCD units; 0 = flat.")]
        public float catBob = 0f;
        [Tooltip("Degrees the cat rocks while walking.")]
        public float catTilt = 0f;
        [Tooltip("Cups ride the straight line from K1 to K5 - the plank - instead of the lane's bent step path, and lean with its slope. RETRO keeps the painted rail's bend and LaneConfig.cupTiltDegrees.")]
        public bool cupsRideStraightRail = false;
        [Tooltip("Degrees a sliding cup rocks about its foot; 0 = rigid.")]
        public float cupWobble = 0f;
        [Tooltip("Rocks per second.")]
        public float cupWobbleHz = 6f;
        [Tooltip("How high a sliding cup hops between rocks, in LCD units.")]
        public float cupBob = 0f;

        [Header("Sound")]
        [Tooltip("The style's sound set: clips only, levels and haptics stay with the scene's AudioConfig. Empty = the scene's set.")]
        public AudioConfig sounds;

        [Header("Actors")]
        public Sprite baristaUp;
        public Sprite baristaDown;
        public Sprite baristaCatch;
        public Sprite baristaMiss;
        public Sprite baristaWipe;
        [Tooltip("Arms up: shooing Sablé off a stool, lifting a knocked-over one (1.1.0). Falls back to the catch pose.")]
        public Sprite baristaReach;
        public Sprite catA;
        public Sprite catB;

        [Header("Café troublemakers (1.1.0) - optional; without them Sablé stands in")]
        [Tooltip("Miro shooing a cat with a tea towel: over his head, then whipped forward.")]
        public Sprite baristaShooA;
        [Tooltip("1.3.0, optional: Miro reaching for a tip, cheering at a golden cup, ducking from lightning.")]
        public Sprite baristaCoin;
        public Sprite baristaCheer;
        public Sprite baristaFlinch;
        [Tooltip("1.3.0, optional: the painted tip coin; without it the scene's plain gold disc stays.")]
        public Sprite tipCoin;
        public Sprite baristaShooB;
        [Tooltip("Paprika, the ginger stray who naps on the stools: trot A/B, lounging, thrown.")]
        public Sprite strayTrotA;
        public Sprite strayTrotB;
        public Sprite strayLounge;
        public Sprite strayLeap;
        [Tooltip("Noir, the black cat who bumps the stools: walk A/B, the shove.")]
        public Sprite bumperWalkA;
        public Sprite bumperWalkB;
        public Sprite bumperBump;
        [Tooltip("Noir up on his hind legs pushing a stool over, and his tail lashing a stool (two frames).")]
        public Sprite bumperRear;
        public Sprite bumperTailA;
        public Sprite bumperTailB;
        [Tooltip("A stool that broke under Miro, in pieces on the floor.")]
        public Sprite stepBroken;

        [Tooltip("One cup for every style: RETRO tints it (white sprite x order colour, GDD 3).")]
        public Sprite cup;
        [Tooltip("ART: a painted cup per order colour, indexed like ModeConfig.orderColors; empty = tint `cup`.")]
        public Sprite[] cupsByOrder = new Sprite[0];
        public Sprite cupBroken;
        public Sprite stain;
        public Sprite orderPanel;
        [Tooltip("Scale of the cup drawn inside the order panel, relative to the panel (ART); RETRO paints a swatch instead.")]
        public Vector2 orderCupScale = new(0.55f, 0.55f);

        [Header("Title and end of shift (ART props; RETRO leaves every sprite empty and keeps the amber text)")]
        [Tooltip("The chalk sign hung in the window behind the title lettering.")]
        public Sprite titleSign;
        [Tooltip("Size of the sign in LCD units; the sprite is 9-sliced to it (the frame keeps its pixels).")]
        public Vector2 titleSignSize = new(8f, 2.8f);
        [Tooltip("An analogue dial behind the clock: with a face the digits give way to hands, and come back only while the brew timer counts.")]
        public Sprite clockFace;
        public float clockFaceWidth = 1.9f;
        [Tooltip("Index cards pinned under the settings toggles; variants alternate along the row.")]
        public Sprite[] toggleCards = new Sprite[0];
        public float toggleCardWidth = 2.2f;
        [Tooltip("The receipt laid on the counter with the shift's result.")]
        public Sprite resultCard;
        [Tooltip("Size of the receipt in LCD units; 9-sliced like the sign.")]
        public Vector2 resultCardSize = new(6.5f, 4.6f);
        [Tooltip("The MENU card is the same paper, taller: seven rows under a heading.")]
        public Vector2 menuCardSize = new(6.8f, 8.5f);
        [Tooltip("Sablé asleep on the counter after the shift; two frames breathe slowly. Empty = no cat.")]
        public Sprite catAsleepA;
        public Sprite catAsleepB;
        [Tooltip("Where the sleeping cat lies, in LCD units (y = the bar line).")]
        public float catAsleepX = 4.3f;
        [Tooltip("Miro wipes the counter on the title screen instead of hiding.")]
        public bool titleBaristaWipes;
        [Tooltip("Feet position of the wiping Miro (LCD units).")]
        public Vector2 titleBaristaPosition = new(3.9f, -3.67f);
        public bool titleBaristaFacesLeft = true;
        public float titleWipePeriod = 0.7f;
        [Tooltip("Lettering on the chalk sign.")]
        public Color signInk = new(0.95f, 0.91f, 0.82f);
        [Tooltip("Lettering on paper props: cards and the receipt.")]
        public Color cardInk = new(0.23f, 0.16f, 0.11f);
        [Tooltip("A switched-off toggle on its card.")]
        public Color cardInkFaded = new(0.63f, 0.55f, 0.45f);
        [Tooltip("NEW BEST and the unlock line on the receipt.")]
        public Color accentInk = new(0.73f, 0.27f, 0.18f);
        [Tooltip("How dark the glass goes at the end of the shift (0 = the loop's default).")]
        [Range(0f, 1f)] public float gameOverDim = 0f;

        [Header("Title layout (LCD units; defaults are the RETRO layout)")]
        public Vector2 titlePosition = new(0f, -0.30f);
        public Vector2 clockPosition = new(0f, 1.30f);
        [Tooltip("BREW tag relative to the clock.")]
        public Vector2 brewTagOffset = new(3.55f, 0.32f);
        public Vector2 togglesPosition = new(0f, -2.30f);
        [Tooltip("One per toggle (sound, haptics, ghosts, skin, screen), relative to togglesPosition; empty = the authored row.")]
        public Vector2[] toggleOffsets = new Vector2[0];
        [Tooltip("Where the label sits on its card, relative to the card centre (a pinned note has its pin up top).")]
        public Vector2 toggleLabelOffset = Vector2.zero;
        public Vector2 resultPosition = Vector2.zero;

        [Header("Type (null = keep the scene's font)")]
        public TMP_FontAsset digitFont;
        public TMP_FontAsset letterFont;
        public TMP_FontAsset textFont;

        [Header("Size multipliers on LaneConfig scales (1 = as authored for RETRO)")]
        public float baristaScale = 1f;
        public float cupScale = 1f;
        public float catScale = 1f;
        public float stainScale = 1f;
        public float machineHeadScale = 1f;
        public float brokenCupScale = 1f;

        [Tooltip("1.3.0 cup sets: CupSetStride sprites per set after the classic one (catalogue order) - the order colours, then the Mode A cup.")]
        public Sprite[] cupSets = new Sprite[0];
        [Tooltip("1.3.0: the soft glow behind a golden cup.")]
        public Sprite cupGlow;

        public const int CupSetStride = 5;
        /// <summary>The slot of a set's Mode A cup; slots below it are the order colours.</summary>
        public const int ModeACup = CupSetStride - 1;

        /// <summary>A cup of set `set` (CupSetCatalog index); null for the classic set or a missing sprite.</summary>
        public Sprite SetCup(int set, int slot)
        {
            int index = (set - 1) * CupSetStride + slot;
            return set > 0 && slot >= 0 && slot < CupSetStride && index < cupSets.Length ? cupSets[index] : null;
        }

        public Sprite CupFor(int colour)
        {
            if (cupsByOrder != null && colour >= 0 && colour < cupsByOrder.Length && cupsByOrder[colour] != null)
                return cupsByOrder[colour];
            return cup;
        }

        /// <summary>True when the style paints cups per colour rather than tinting one mask.</summary>
        public bool HasPaintedCups => cupsByOrder != null && cupsByOrder.Length > 0 && cupsByOrder[0] != null;
    }
}
