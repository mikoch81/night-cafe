using System;
using UnityEngine;

namespace NightCafe.Core
{
    public enum Language
    {
        English,
        Polish
    }

    /// <summary>Every line the game shows, by meaning. Formats take their numbers in {0}, {1}.</summary>
    public enum Txt
    {
        TitleTapToStart,
        DemoTapToStart,
        EndOfShift,
        TapToRestart,
        NewBest,
        /// <summary>The record on the receipt: {0} = the score.</summary>
        BestScore,
        /// <summary>{0} = place on the list, {1} = the record.</summary>
        OnList,
        /// <summary>{0} = the skin's name.</summary>
        SkinUnlocked,
        /// <summary>The HUD's record, in the lettering font - no diacritics there. {0} = the score.</summary>
        HudBest,
        /// <summary>The HUD's level, in the lettering font - no diacritics there. {0} = the level.</summary>
        HudLevel,
        Paused,
        Menu,
        Resume,
        Close,
        Music,
        Sound,
        On,
        Off,
        Mode,
        TopTen,
        OnlineTopTen,
        EndShift,
        QuitGame,
        NoShiftsYet,
        Back,
        LanguageRow,
        /// <summary>{0} = the level.</summary>
        LevelBanner,
        RushHour,
        QuietSpell,
        FullSpeed,
        TerribleTen,
        Blackout,
        TipPop,
        Brew,
        TutorialButtons,
        TutorialCatch,
        TutorialStains,
        RankingCard,
        AwardsCard,
        DailyCard,
        DailyBanner,
        DailyScored,
        DailyPractice,
        StatsLine,
        MissionsCard,
        MissionsHeader,
        /// <summary>Ten lines in MissionKind's order ({0} = the target): Loc.Mission picks by offset.</summary>
        MissionCups,
        MissionStreak,
        MissionScore,
        MissionTips,
        MissionGolden,
        MissionShoo,
        MissionRepair,
        MissionLevel,
        MissionDaily,
        MissionBlackout,
        MissionDone,
        /// <summary>{0} = the day streak, {1} = missions finished so far.</summary>
        MissionsFooter,
        /// <summary>{0} = the cup set, {1} = the missions it takes.</summary>
        NextCups,
        WinterCupsHint,
        /// <summary>{0} = the selected cup set.</summary>
        CupsRow,
        MissionDoneNote,
        /// <summary>{0} = the cup set.</summary>
        CupsUnlocked,
        Share,
        /// <summary>{0} = the day's score, {1} = the Store link.</summary>
        ShareText,
        Count
    }

    /// <summary>
    /// The English and Polish copy (1.1.0, review 2026-09-26). Pure lookup; the language comes
    /// from the settings (first run: the phone's language). Lines that land in the chalk
    /// lettering font (Cabin Sketch: the score board's BEST and LV) keep to ASCII - it has no
    /// Polish diacritics; everything else is set in Patrick Hand, which has them all.
    /// </summary>
    public static class Loc
    {
        static readonly string[] English = new string[(int)Txt.Count];
        static readonly string[] Polish = new string[(int)Txt.Count];

        static readonly string[] SkinsEn = { "WALNUT", "ASH", "ONYX", "NEON" };
        static readonly string[] SkinsPl = { "ORZECH", "JESION", "ONYKS", "NEON" };
        static readonly string[] CupSetsEn = { "CLASSIC", "PORCELAIN", "ENAMEL", "WINTER", "MIDNIGHT" };
        static readonly string[] CupSetsPl = { "KLASYCZNE", "PORCELANA", "EMALIA", "ZIMOWE", "NOCNE" };
        static readonly string[] OrdersEn = { "ESPRESSO", "CARAMEL", "LATTE", "DECAF" };
        static readonly string[] OrdersPl = { "ESPRESSO", "KARMEL", "LATTE", "BEZ KOFEINY" };

        static Loc()
        {
            Add(Txt.TitleTapToStart, "NIGHT CAFÉ\nTAP TO START", "NIGHT CAFÉ\nDOTKNIJ, BY ZACZĄĆ");
            Add(Txt.DemoTapToStart, "DEMO - TAP TO START", "DEMO - DOTKNIJ, BY ZACZĄĆ");
            Add(Txt.EndOfShift, "END OF SHIFT", "KONIEC ZMIANY");
            Add(Txt.TapToRestart, "TAP TO RESTART", "DOTKNIJ: NOWA ZMIANA");
            Add(Txt.NewBest, "NEW BEST!", "NOWY REKORD!");
            Add(Txt.BestScore, "BEST {0:000}", "REKORD {0:000}");
            Add(Txt.OnList, "#{0} ON LIST · BEST {1:000}", "#{0} NA LIŚCIE · REKORD {1:000}");
            Add(Txt.SkinUnlocked, "{0} UNLOCKED", "{0} ODBLOKOWANY");
            Add(Txt.HudBest, "BEST {0:000}", "REKORD {0:000}");
            Add(Txt.HudLevel, "LV {0}", "POZ {0}");
            Add(Txt.Paused, "PAUSED", "PAUZA");
            Add(Txt.Menu, "MENU", "MENU");
            Add(Txt.Resume, "RESUME", "WZNÓW");
            Add(Txt.Close, "CLOSE", "ZAMKNIJ");
            Add(Txt.Music, "MUSIC", "MUZYKA");
            Add(Txt.Sound, "SOUND", "DŹWIĘKI");
            Add(Txt.On, "ON", "WŁ.");
            Add(Txt.Off, "OFF", "WYŁ.");
            Add(Txt.Mode, "MODE", "TRYB");
            Add(Txt.TopTen, "TOP 10", "TOP 10");
            Add(Txt.OnlineTopTen, "ONLINE TOP 10", "RANKING ONLINE");
            Add(Txt.EndShift, "END SHIFT", "ZAKOŃCZ ZMIANĘ");
            Add(Txt.QuitGame, "QUIT GAME", "WYJDŹ Z GRY");
            Add(Txt.NoShiftsYet, "NO SHIFTS YET", "JESZCZE ŻADNEJ ZMIANY");
            Add(Txt.Back, "BACK", "WRÓĆ");
            Add(Txt.LanguageRow, "LANGUAGE  EN", "JĘZYK  PL");
            Add(Txt.LevelBanner, "LEVEL {0}", "POZIOM {0}");
            Add(Txt.RushHour, "RUSH HOUR", "GODZINA SZCZYTU");
            Add(Txt.QuietSpell, "QUIET SPELL", "CHWILA SPOKOJU");
            Add(Txt.FullSpeed, "FULL SPEED", "PEŁNA PARA");
            Add(Txt.TerribleTen, "TERRIBLE TEN", "STRASZNA DZIESIĄTKA");
            Add(Txt.Blackout, "BLACKOUT", "AWARIA PRĄDU");
            Add(Txt.TipPop, "TIP +{0}", "NAPIWEK +{0}");
            Add(Txt.Brew, "BREW", "PARZENIE");
            Add(Txt.TutorialButtons, "Press the glowing button:\nI'll run to that machine.", "Wciśnij świecący przycisk:\npobiegnę pod ten ekspres.");
            Add(Txt.TutorialCatch, "Catch every cup\nat the end of its shelf!", "Łap każdy kubek\nna końcu półki!");
            Add(Txt.RankingCard, "RANKING", "RANKING");
            Add(Txt.AwardsCard, "TROPHIES", "TROFEA");
            Add(Txt.DailyCard, "DAILY", "DZIŚ");
            Add(Txt.DailyBanner, "DAILY CHALLENGE", "WYZWANIE DNIA");
            Add(Txt.DailyScored, "DAILY SCORE SENT", "WYNIK DNIA ZAPISANY");
            Add(Txt.DailyPractice, "PRACTICE · TODAY {0}", "TRENING · DZIŚ {0}");
            Add(Txt.StatsLine, "SHIFTS {0} · CUPS {1}\nBEST STREAK {2} · LEVEL {3}", "ZMIANY {0} · KUBKI {1}\nSERIA {2} · POZIOM {3}");
            Add(Txt.MissionsCard, "TASKS", "ZADANIA");
            Add(Txt.MissionsHeader, "TODAY'S TASKS", "ZADANIA DNIA");
            Add(Txt.MissionCups, "CATCH {0} CUPS", "ZŁAP {0} KUBKÓW");
            Add(Txt.MissionStreak, "{0} CUPS IN A ROW", "{0} KUBKÓW Z RZĘDU");
            Add(Txt.MissionScore, "SCORE {0} IN ONE SHIFT", "{0} PKT W JEDNEJ ZMIANIE");
            Add(Txt.MissionTips, "PICK UP {0} TIPS", "ZBIERZ {0} NAPIWKI");
            Add(Txt.MissionGolden, "CATCH A GOLDEN CUP", "ZŁAP ZŁOTY KUBEK");
            Add(Txt.MissionShoo, "SHOO PAPRIKA OFF A STOOL", "PRZEGOŃ PAPRIKĘ Z TABORETU");
            Add(Txt.MissionRepair, "SET A STOOL BACK UP", "POSTAW PRZEWRÓCONY TABORET");
            Add(Txt.MissionLevel, "REACH LEVEL {0}", "DOJDŹ DO POZIOMU {0}");
            Add(Txt.MissionDaily, "PLAY THE DAILY CHALLENGE", "ZAGRAJ WYZWANIE DNIA");
            Add(Txt.MissionBlackout, "SIT OUT A BLACKOUT", "PRZETRWAJ AWARIĘ PRĄDU");
            Add(Txt.MissionDone, "DONE", "GOTOWE");
            Add(Txt.MissionsFooter, "DAY STREAK {0} · DONE {1}", "SERIA DNI {0} · WYKONANE {1}");
            Add(Txt.NextCups, "{0} CUPS: AT {1} TASKS", "KUBKI {0}: PO {1} ZADANIACH");
            Add(Txt.WinterCupsHint, "WINTER CUPS: 3 DAYS IN A ROW", "KUBKI ZIMOWE: 3 DNI Z RZĘDU");
            Add(Txt.CupsRow, "CUPS  {0}", "KUBKI  {0}");
            Add(Txt.MissionDoneNote, "TASK DONE", "ZADANIE WYKONANE");
            Add(Txt.CupsUnlocked, "NEW CUPS: {0}", "NOWE KUBKI: {0}");
            Add(Txt.Share, "SHARE", "UDOSTĘPNIJ");
            Add(Txt.ShareText, "Night Café · DAILY {0:000}. Can you beat me?\n{1}", "Night Café · DZIŚ {0:000}. Pobijesz mnie?\n{1}");
            Add(Txt.TutorialStains, "Three broken cups\nand the shift is over.", "Trzy stłuczone kubki\ni koniec zmiany.");
        }

        static void Add(Txt key, string english, string polish)
        {
            English[(int)key] = english;
            Polish[(int)key] = polish;
        }

        public static Language Current { get; private set; } = Language.English;

        /// <summary>Raised after the language changes, so views re-render their copy.</summary>
        public static event Action Changed;

        public static void Set(Language language)
        {
            if (language == Current)
                return;

            Current = language;
            Changed?.Invoke();
        }

        /// <summary>The first-run default: Polish on a Polish phone, English everywhere else.</summary>
        public static Language FromSystem(SystemLanguage system) =>
            system == SystemLanguage.Polish ? Language.Polish : Language.English;

        public static string T(Txt key) => (Current == Language.Polish ? Polish : English)[(int)key];

        public static string F(Txt key, params object[] args) => string.Format(T(key), args);

        /// <summary>A setting's state word, ON / WŁ.</summary>
        public static string OnOff(bool on) => T(on ? Txt.On : Txt.Off);

        /// <summary>A shell skin's name by its catalogue index (walnut, ash, onyx, neon).</summary>
        public static string Skin(int index, string fallback) => Pick(SkinsEn, SkinsPl, index, fallback);

        /// <summary>A cup set's name by its catalogue index.</summary>
        public static string CupSet(int index, string fallback) => Pick(CupSetsEn, CupSetsPl, index, fallback);

        /// <summary>A daily mission's line; `kind` is the MissionKind as a number.</summary>
        public static string Mission(int kind, int target) => F(Txt.MissionCups + kind, target);

        /// <summary>A Mode B order's name by colour index (espresso, caramel, latte, decaf).</summary>
        public static string Order(int index, string fallback) => Pick(OrdersEn, OrdersPl, index, fallback);

        static string Pick(string[] en, string[] pl, int index, string fallback)
        {
            string[] table = Current == Language.Polish ? pl : en;
            return index >= 0 && index < table.Length ? table[index] : fallback;
        }

        /// <summary>Every key has a line in both languages (a test checks this).</summary>
        public static bool Complete(out Txt missing)
        {
            for (int i = 0; i < (int)Txt.Count; i++)
            {
                if (string.IsNullOrEmpty(English[i]) || string.IsNullOrEmpty(Polish[i]))
                {
                    missing = (Txt)i;
                    return false;
                }
            }

            missing = Txt.Count;
            return true;
        }
    }
}
