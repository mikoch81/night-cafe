using NightCafe.Config;
using NightCafe.Gameplay;
using TMPro;
using UnityEngine;

namespace NightCafe.UI
{
    /// <summary>
    /// Pushes a ScreenStyle into every renderer of the LCD scene: sprites, tints, fonts, the
    /// counter planks and the title props. The scene generator wires the references; the game
    /// loop calls Apply once at start.
    /// </summary>
    public sealed class ScreenStyleApplier : MonoBehaviour
    {
        [Header("Palette (lettering without a paper prop under it)")]
        [SerializeField] Color activeAmber = new(1f, 0.788f, 0.4f);

        [Header("Scene")]
        [SerializeField] SpriteRenderer background;
        [SerializeField] GameObject plankRoot;
        [SerializeField] SpriteRenderer[] planks = new SpriteRenderer[0];
        [SerializeField] SpriteRenderer[] steps = new SpriteRenderer[0];
        [SerializeField] SpriteRenderer[] machineHeads = new SpriteRenderer[0];
        [SerializeField] SpriteRenderer scoreBoard;

        [Header("Actors")]
        [SerializeField] PlayerPositionController barista;
        [SerializeField] SpriteRenderer baristaRenderer;
        [SerializeField] CatCrossingView cat;
        [SerializeField] SpriteRenderer catRenderer;
        [SerializeField] StainStripView stains;
        [SerializeField] SpriteRenderer[] brokenCups = new SpriteRenderer[0];
        [SerializeField] OrderPanelView orderPanel;

        [Header("Type")]
        [SerializeField] TMP_Text[] digitTexts = new TMP_Text[0];
        [SerializeField] TMP_Text[] letterTexts = new TMP_Text[0];
        [SerializeField] TMP_Text[] bodyTexts = new TMP_Text[0];

        [Header("Title and end of shift")]
        [SerializeField] HudView hud;
        [SerializeField] TitleToggleView toggles;
        [SerializeField] ClockWidget clock;
        [SerializeField] Transform titleGroup;
        [SerializeField] Transform clockGroup;
        [SerializeField] Transform togglesGroup;
        [SerializeField] Transform resultGroup;
        [SerializeField] Transform brewTag;
        [SerializeField] SpriteRenderer titleSign;
        [Tooltip("Toggle labels and the cards under them, in the same order (music, sound, haptics, skin).")]
        [SerializeField] TMP_Text[] toggleLabels = new TMP_Text[0];
        [SerializeField] SpriteRenderer[] toggleCards = new SpriteRenderer[0];
        [SerializeField] SpriteRenderer demoBacking;
        [SerializeField] SpriteRenderer resultCard;
        [SerializeField] PauseMenuView menu;
        [Tooltip("The MENU card: the receipt paper, 9-sliced to ScreenStyle.menuCardSize.")]
        [SerializeField] SpriteRenderer menuCard;
        [Tooltip("Lettering that sits on the chalk sign (signInk in the painted style).")]
        [SerializeField] TMP_Text[] signTexts = new TMP_Text[0];
        [Tooltip("Lettering that sits on paper (cardInk in the painted style).")]
        [SerializeField] TMP_Text[] cardTexts = new TMP_Text[0];

        [Header("Authored scales (LaneConfig), multiplied by the style")]
        [SerializeField] float baristaScale = 0.42f;
        [SerializeField] float catScale = 0.35f;
        [SerializeField] float stainScale = 0.35f;
        [SerializeField] float machineHeadScale = 0.5f;
        [SerializeField] float brokenCupScale = 0.5f;
        [SerializeField] float cupScale = 0.5f;

        TMP_FontAsset[] _digitDefaults, _letterDefaults, _bodyDefaults;
        Vector3[] _stepHomes;
        Vector3[] _plankHomes;
        float[] _plankLengths;
        Vector3[] _toggleHomes;

        public ScreenStyle Current { get; private set; }

        public void Apply(ScreenStyle style)
        {
            if (style == null)
                return;

            Current = style;
            RememberFonts();

            Color actor = Color.white;
            Color unlit = Color.clear;

            if (background != null && style.background != null)
                background.sprite = style.background;

            if (plankRoot != null)
                plankRoot.SetActive(style.plank != null || style.step != null);

            _stepHomes ??= System.Array.ConvertAll(steps, s => s != null ? s.transform.localPosition : Vector3.zero);
            for (int i = 0; i < steps.Length; i++)
            {
                if (steps[i] == null) continue;
                steps[i].sprite = style.step;
                steps[i].enabled = style.step != null;
                steps[i].transform.localPosition = _stepHomes[i] + (Vector3)style.baristaOffset;
                steps[i].transform.localScale = Vector3.one * (baristaScale * style.baristaScale);
            }
            _plankHomes ??= System.Array.ConvertAll(planks, p => p != null ? p.transform.localPosition : Vector3.zero);
            // Sliced draw mode: the setup sized each plank along its rail segment (K1..K5). Assigning
            // a sprite resets a sliced renderer to the sprite's own width (6.2 units, a unit past K5 and
            // under the stools - review 2026-09-26: "cups drop before the ramp ends"), so the lengths
            // are taken before the first assignment and put back every time.
            _plankLengths ??= System.Array.ConvertAll(planks, p => p != null ? p.size.x : 0f);
            for (int i = 0; i < planks.Length; i++)
            {
                SpriteRenderer plank = planks[i];
                if (plank == null) continue;
                plank.sprite = style.plank;
                plank.enabled = style.plank != null;
                plank.transform.localPosition = _plankHomes[i] + (Vector3)style.plankOffset;
                plank.size = new Vector2(_plankLengths[i], style.plankHeight);
            }

            if (scoreBoard != null)
            {
                scoreBoard.sprite = style.scoreBoard;
                scoreBoard.enabled = style.scoreBoard != null;
            }

            foreach (SpriteRenderer head in machineHeads)
            {
                if (head == null) continue;
                if (style.machineHead != null) head.sprite = style.machineHead;
                head.color = Color.white;
                Vector3 s = head.transform.localScale;
                float magnitude = machineHeadScale * style.machineHeadScale;
                head.transform.localScale = new Vector3(Mathf.Sign(s.x) * magnitude, magnitude, 1f);
            }

            if (barista != null)
            {
                barista.SetPoses(style.baristaUp, style.baristaDown, style.baristaCatch, style.baristaMiss, style.baristaWipe);
                barista.SetReachPose(style.baristaReach);
                barista.SetShooPoses(style.baristaShooA, style.baristaShooB);
                barista.SetEventPoses(style.baristaCoin, style.baristaCheer, style.baristaFlinch);
                barista.SetScale(baristaScale * style.baristaScale);
                barista.SetOffset(style.baristaOffset);
                barista.SetMoveSeconds(style.moveSeconds);
            }
            if (baristaRenderer != null)
                baristaRenderer.color = actor;

            if (cat != null)
            {
                cat.SetFrames(style.catA, style.catB);
                cat.SetMotion(style.catBob, style.catTilt);
            }
            if (catRenderer != null)
            {
                catRenderer.color = actor;
                catRenderer.transform.localScale = Vector3.one * (catScale * style.catScale);
            }

            if (stains != null)
                stains.SetStyle(style.stain, actor, unlit, stainScale * style.stainScale);

            foreach (SpriteRenderer broken in brokenCups)
            {
                if (broken == null) continue;
                if (style.cupBroken != null) broken.sprite = style.cupBroken;
                broken.color = actor;
                broken.transform.localScale = Vector3.one * (brokenCupScale * style.brokenCupScale);
            }

            if (orderPanel != null)
                orderPanel.SetStyle(style.orderPanel, style.HasPaintedCups ? style.cupsByOrder : null, style.orderCupScale);

            CupSkin.Set(style, Color.white, cupScale * style.cupScale);

            ApplyFonts(digitTexts, _digitDefaults, style.digitFont);
            ApplyFonts(letterTexts, _letterDefaults, style.letterFont);
            ApplyFonts(bodyTexts, _bodyDefaults, style.textFont);

            ApplyTitleProps(style);
        }

        /// <summary>
        /// The title and end-of-shift dressing: a sign, cards and a receipt under the lettering
        /// (hidden when the style has none), the clock's dial, the layout, and ink instead of
        /// amber wherever the words land on paper. Without props everything reads as authored.
        /// </summary>
        void ApplyTitleProps(ScreenStyle style)
        {
            bool paper = style.titleSign != null || style.resultCard != null || style.toggleCards.Length > 0;

            if (titleGroup != null) titleGroup.localPosition = style.titlePosition;
            if (clockGroup != null) clockGroup.localPosition = style.clockPosition;
            if (brewTag != null) brewTag.localPosition = style.brewTagOffset;
            if (togglesGroup != null) togglesGroup.localPosition = style.togglesPosition;
            if (resultGroup != null) resultGroup.localPosition = style.resultPosition;

            FitSliced(titleSign, style.titleSign, style.titleSignSize);
            FitSliced(resultCard, style.resultCard, style.resultCardSize);
            FitSliced(menuCard, style.resultCard, style.menuCardSize);

            _toggleHomes ??= System.Array.ConvertAll(toggleLabels, l => l != null ? l.transform.localPosition : Vector3.zero);
            for (int i = 0; i < toggleLabels.Length; i++)
            {
                Vector3 at = i < style.toggleOffsets.Length ? (Vector3)style.toggleOffsets[i] : _toggleHomes[i];
                if (toggleLabels[i] != null)
                    toggleLabels[i].transform.localPosition = at + (Vector3)style.toggleLabelOffset;
                if (i >= toggleCards.Length)
                    continue;
                Sprite card = style.toggleCards.Length > 0 ? style.toggleCards[i % style.toggleCards.Length] : null;
                Fit(toggleCards[i], card, style.toggleCardWidth);
                if (toggleCards[i] != null)
                    toggleCards[i].transform.localPosition = at;
            }

            // The demo prompt has no prop of its own: a strip of dark glass keeps it legible over the painting.
            if (demoBacking != null)
                demoBacking.enabled = true;

            if (clock != null)
                clock.SetDial(style.clockFace, style.clockFaceWidth, style.cardInk);

            Color signInk = style.titleSign != null ? style.signInk : activeAmber;
            foreach (TMP_Text text in signTexts)
                if (text != null) text.color = signInk;

            Color cardInk = paper ? style.cardInk : activeAmber;
            foreach (TMP_Text text in cardTexts)
                if (text != null) text.color = cardInk;

            if (toggles != null)
                toggles.SetColors(paper ? style.cardInk : activeAmber, paper ? style.cardInkFaded : activeAmber * 0.5f);
            if (hud != null)
                hud.SetRecordColors(cardInk, paper ? style.accentInk : activeAmber);
            if (menu != null)
                menu.SetColors(style.resultCard != null ? style.cardInk : activeAmber,
                    style.resultCard != null ? style.cardInkFaded : activeAmber * 0.5f);
        }

        /// <summary>Shows `sprite` scaled to `width` LCD units, or hides the renderer when there is none.</summary>
        static void Fit(SpriteRenderer renderer, Sprite sprite, float width)
        {
            if (renderer == null)
                return;

            renderer.sprite = sprite;
            renderer.enabled = sprite != null;
            if (sprite != null && sprite.bounds.size.x > 0f)
                renderer.transform.localScale = Vector3.one * (width / sprite.bounds.size.x);
        }

        /// <summary>A 9-sliced prop stretched to `size` LCD units (its borders keep their pixels), or hidden.</summary>
        static void FitSliced(SpriteRenderer renderer, Sprite sprite, Vector2 size)
        {
            if (renderer == null)
                return;

            renderer.sprite = sprite;
            renderer.enabled = sprite != null;
            renderer.drawMode = SpriteDrawMode.Sliced;
            renderer.size = size;
            renderer.transform.localScale = Vector3.one;
        }

        void RememberFonts()
        {
            _digitDefaults ??= Fonts(digitTexts);
            _letterDefaults ??= Fonts(letterTexts);
            _bodyDefaults ??= Fonts(bodyTexts);
        }

        static TMP_FontAsset[] Fonts(TMP_Text[] texts)
        {
            var result = new TMP_FontAsset[texts.Length];
            for (int i = 0; i < texts.Length; i++)
                result[i] = texts[i] != null ? texts[i].font : null;
            return result;
        }

        static void ApplyFonts(TMP_Text[] texts, TMP_FontAsset[] defaults, TMP_FontAsset font)
        {
            for (int i = 0; i < texts.Length; i++)
            {
                if (texts[i] == null) continue;
                TMP_FontAsset target = font != null ? font : defaults[i];
                if (target != null && texts[i].font != target)
                    texts[i].font = target;
            }
        }
    }
}
