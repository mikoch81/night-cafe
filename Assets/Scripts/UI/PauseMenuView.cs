using System.Collections.Generic;
using System.Text;
using NightCafe.Core;
using NightCafe.Services;
using TMPro;
using UnityEngine;

namespace NightCafe.UI
{
    /// <summary>What a tap on the menu card asks for; the game loop carries it out.</summary>
    public enum MenuAction
    {
        None,
        Resume,
        ToggleMusic,
        ToggleSound,
        FlipMode,
        ShowScores,
        Back,
        EndShift,
        Quit,
        ToggleLanguage,
        OnlineScores,
        NextCupSet
    }

    /// <summary>
    /// The MENU card (review 2026-09-26): a paper card over the dimmed screen, opened by the
    /// MENU pill on the body or the Android back button, in every state. Rows: resume, music,
    /// sound, mode A/B, the local top 10, end shift and quit. A second page lists the scores.
    /// The view only draws and hit-tests; GameLoopController decides what each row does.
    /// </summary>
    public sealed class PauseMenuView : MonoBehaviour
    {
        [SerializeField] GameObject root;
        [SerializeField] TMP_Text header;
        [SerializeField] TMP_Text resumeRow;
        [SerializeField] TMP_Text musicRow;
        [SerializeField] TMP_Text soundRow;
        [SerializeField] TMP_Text modeRow;
        [SerializeField] TMP_Text scoresRow;
        [SerializeField] TMP_Text endShiftRow;
        [SerializeField] TMP_Text quitRow;
        [SerializeField] TMP_Text languageRow;
        [Tooltip("Google Play Games leaderboard (stage 3); faded when the online board is not set up.")]
        [SerializeField] TMP_Text onlineRow;
        [SerializeField] GameObject mainPage;
        [SerializeField] GameObject scoresPage;
        [SerializeField] TMP_Text scoresText;
        [SerializeField] TMP_Text backRow;
        [Tooltip("1.3.0: the cup-set row on the daily missions page (the scores page with other words).")]
        [SerializeField] TMP_Text cupsRow;
        [Tooltip("1.3.0: the cup set on the main page; a tap picks the next unlocked one.")]
        [SerializeField] TMP_Text cupSetRow;

        string _cups = "";

        /// <summary>The words of the cup-set row ("CUPS  PORCELAIN"); shown at the next Render.</summary>
        public void SetCups(string text) => _cups = text;
        [Tooltip("Tap box around a row, in LCD units.")]
        [SerializeField] Vector2 rowHitSize = new(6.2f, 0.8f);
        [SerializeField] Color ink = new(0.23f, 0.16f, 0.11f);
        [SerializeField] Color fadedInk = new(0.63f, 0.55f, 0.45f);

        bool _inRound;
        bool _online;
        TMP_Text _flashRow;
        float _flashLeft;
        Vector3 _flashScale;
        const float FlashSeconds = 0.15f;

        public bool IsOpen => root != null && root.activeSelf;

        public bool ShowingScores => IsOpen && scoresPage != null && scoresPage.activeSelf;

        void Awake()
        {
            if (root != null)
                root.SetActive(false);
        }

        /// <summary>Screen style: the ink of the paper props.</summary>
        public void SetColors(Color on, Color off)
        {
            ink = on;
            fadedInk = off;
        }

        /// <param name="inRound">A live shift is paused under the card: RESUME and END SHIFT apply.</param>
        /// <param name="online">The online leaderboard exists (Play Games set up): its row is live.</param>
        public void Open(bool inRound, SettingsService settings, GameMode mode, bool online = false)
        {
            _inRound = inRound;
            _online = online;
            if (root != null)
                root.SetActive(true);
            ShowMain();
            Render(settings, mode);
        }

        public void Close()
        {
            if (root != null)
                root.SetActive(false);
        }

        public void ShowMain()
        {
            SetActive(mainPage, true);
            SetActive(scoresPage, false);
        }

        public void Render(SettingsService settings, GameMode mode)
        {
            Set(header, Loc.T(_inRound ? Txt.Paused : Txt.Menu), ink);
            Set(resumeRow, Loc.T(_inRound ? Txt.Resume : Txt.Close), ink);
            // OFF stays in full ink: faded means "not available here", not "switched off".
            Set(musicRow, $"{Loc.T(Txt.Music)}  {Loc.OnOff(settings.MusicEnabled)}", ink);
            Set(soundRow, $"{Loc.T(Txt.Sound)}  {Loc.OnOff(settings.SfxEnabled)}", ink);
            Set(modeRow, $"{Loc.T(Txt.Mode)}  {mode.Letter()}", ink);
            Set(cupSetRow, _cups, ink);
            Set(scoresRow, Loc.T(Txt.TopTen), ink);
            Set(onlineRow, Loc.T(Txt.OnlineTopTen), _online ? ink : fadedInk);
            Set(languageRow, Loc.T(Txt.LanguageRow), ink);
            Set(endShiftRow, Loc.T(Txt.EndShift), _inRound ? ink : fadedInk);
            Set(quitRow, Loc.T(Txt.QuitGame), ink);
        }

        /// <summary>The local list for one mode, best first, with a BACK row under it.</summary>
        public void ShowScores(GameMode mode, IReadOnlyList<ScoreEntry> scores, string stats = null)
        {
            SetActive(mainPage, false);
            SetActive(scoresPage, true);
            ShowPage($"{Loc.T(Txt.TopTen)} · {mode.Letter()}", FormatScores(scores)
                + (string.IsNullOrEmpty(stats) ? "" : $"\n\n<size=85%>{stats}</size>"), null);
        }

        /// <summary>1.3.0: the day's missions on the same page, with the cup-set row above BACK.</summary>
        public void ShowMissions(string body, string cups)
        {
            SetActive(mainPage, false);
            SetActive(scoresPage, true);
            ShowPage(Loc.T(Txt.MissionsHeader), body, cups);
        }

        void ShowPage(string title, string body, string cups)
        {
            Set(header, title, ink);
            Set(backRow, Loc.T(Txt.Back), ink);
            Set(cupsRow, cups ?? "", ink);
            if (cupsRow != null)
                cupsRow.gameObject.SetActive(cups != null);
            if (scoresText != null)
            {
                scoresText.text = body;
                scoresText.color = ink;
            }
        }

        public static string FormatScores(IReadOnlyList<ScoreEntry> scores)
        {
            if (scores == null || scores.Count == 0)
                return Loc.T(Txt.NoShiftsYet);

            var text = new StringBuilder();
            for (int i = 0; i < scores.Count && i < ProfileService.TopScoreCount; i++)
            {
                if (i > 0)
                    text.Append('\n');
                string date = string.IsNullOrEmpty(scores[i].date) ? "" : "   " + scores[i].date;
                text.Append($"{i + 1,2}.  {scores[i].score:000}{date}");
            }

            return text.ToString();
        }

        /// <summary>Which row a tap in the LCD scene landed on; taps elsewhere on the card do nothing.</summary>
        public MenuAction Hit(Vector3 lcdPoint)
        {
            if (!IsOpen)
                return MenuAction.None;

            if (ShowingScores)
                return LcdHit.Hits(backRow, lcdPoint, rowHitSize) ? Flash(backRow, MenuAction.Back)
                    : LcdHit.Hits(cupsRow, lcdPoint, rowHitSize) ? Flash(cupsRow, MenuAction.NextCupSet)
                    : MenuAction.None;

            // The row whose middle is nearest wins (1.2.0): the boxes touch, and a tap between
            // two rows used to go to the upper one.
            TMP_Text best = null;
            MenuAction action = MenuAction.None;
            float bestDistance = float.MaxValue;
            void Try(TMP_Text row, MenuAction rowAction, bool live = true)
            {
                if (!live || !LcdHit.Hits(row, lcdPoint, rowHitSize))
                    return;

                float distance = Mathf.Abs(row.transform.position.y - lcdPoint.y);
                if (distance >= bestDistance)
                    return;

                bestDistance = distance;
                best = row;
                action = rowAction;
            }

            Try(resumeRow, MenuAction.Resume);
            Try(musicRow, MenuAction.ToggleMusic);
            Try(soundRow, MenuAction.ToggleSound);
            Try(modeRow, MenuAction.FlipMode);
            Try(cupSetRow, MenuAction.NextCupSet);
            Try(scoresRow, MenuAction.ShowScores);
            Try(onlineRow, MenuAction.OnlineScores, _online);
            Try(languageRow, MenuAction.ToggleLanguage);
            Try(endShiftRow, MenuAction.EndShift, _inRound);
            Try(quitRow, MenuAction.Quit);
            return best != null ? Flash(best, action) : MenuAction.None;
        }

        /// <summary>The tapped row swells for a moment, so a tap is seen before its result.</summary>
        MenuAction Flash(TMP_Text row, MenuAction action)
        {
            EndFlash();
            _flashRow = row;
            _flashScale = row.transform.localScale;
            _flashLeft = FlashSeconds;
            return action;
        }

        void EndFlash()
        {
            if (_flashRow != null)
                _flashRow.transform.localScale = _flashScale;
            _flashRow = null;
        }

        void Update()
        {
            if (_flashRow == null)
                return;

            _flashLeft -= Time.unscaledDeltaTime;
            if (_flashLeft <= 0f)
            {
                EndFlash();
                return;
            }

            _flashRow.transform.localScale = _flashScale * (1f + 0.12f * Mathf.Sin(_flashLeft / FlashSeconds * Mathf.PI));
        }

        static void Set(TMP_Text text, string value, Color colour)
        {
            if (text == null)
                return;

            text.text = value;
            text.color = colour;
        }

        static void SetActive(GameObject go, bool active)
        {
            if (go != null)
                go.SetActive(active);
        }
    }
}
