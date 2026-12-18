using System;
using System.Collections.Generic;
using System.IO;
using NightCafe.Core;
using UnityEngine;

namespace NightCafe.Services
{
    /// <summary>Where the profile JSON lives; null means nothing saved yet.</summary>
    public interface IProfileStore
    {
        string Load();
        void Save(string json);
    }

    /// <summary>GDD 6: highscores as JSON in Application.persistentDataPath.</summary>
    public sealed class FileProfileStore : IProfileStore
    {
        readonly string _path;

        public FileProfileStore(string path)
        {
            _path = path;
        }

        public static FileProfileStore Default() =>
            new(Path.Combine(Application.persistentDataPath, "profile.json"));

        public string Load()
        {
            try
            {
                return File.Exists(_path) ? File.ReadAllText(_path) : null;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[NightCafe] Could not read profile: {e.Message}");
                return null;
            }
        }

        /// <summary>
        /// Writes beside the file and swaps it in, so a process kill mid-write (Android does
        /// that to backgrounded apps) leaves the previous profile intact instead of a truncated one.
        /// </summary>
        public void Save(string json)
        {
            string temp = _path + ".tmp";
            try
            {
                File.WriteAllText(temp, json);

                if (File.Exists(_path))
                    File.Replace(temp, _path, null);
                else
                    File.Move(temp, _path);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[NightCafe] Could not save profile: {e.Message}");
            }
        }
    }

    public sealed class InMemoryProfileStore : IProfileStore
    {
        public string Json { get; private set; }

        public InMemoryProfileStore(string json = null)
        {
            Json = json;
        }

        public string Load() => Json;

        public void Save(string json) => Json = json;
    }

    /// <summary>One finished shift on the local score list.</summary>
    [Serializable]
    public struct ScoreEntry
    {
        public int mode;
        public int score;
        /// <summary>Local date, yyyy-MM-dd.</summary>
        public string date;

        public ScoreEntry(GameMode mode, int score, DateTime when)
        {
            this.mode = (int)mode;
            this.score = score;
            date = when.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>Serialised shape; public fields because JsonUtility ignores properties.</summary>
    [Serializable]
    public sealed class ProfileData
    {
        /// <summary>2: the local top-10 list per mode (1.1.0). A schema-1 file simply has no list yet.</summary>
        public const int CurrentSchema = 2;

        /// <summary>Bumped when the shape changes, so a later build can migrate instead of guessing.</summary>
        public int schemaVersion = CurrentSchema;

        public int[] bestScores = new int[GameModeExtensions.Count];
        public List<ScoreEntry> topScores = new();
        public List<string> unlockedSkins = new();
        public string selectedSkin = "";
        public int selectedMode;

        /// <summary>1.2.0: the first-shift tutorial was played (an older profile with a score counts as done).</summary>
        public bool tutorialDone;

        /// <summary>1.2.0 statistics.</summary>
        public int shiftsPlayed;
        public int cupsCaught;
        public int longestStreak;
        public int highestLevel;

        /// <summary>1.2.0 daily challenge: the UTC day (yyyy-MM-dd) of the last scored attempt, and its score.</summary>
        public string dailyDate = "";
        public int dailyScore;

        /// <summary>1.3.0 totals.</summary>
        public int tipsCollected;
        public int goldenCaught;

        /// <summary>1.3.0 daily missions: the UTC day the progress belongs to, and the progress per mission.</summary>
        public string missionDay = "";
        public int[] missionProgress = new int[DailyMissions.PerDay];
        public int missionsDone;
        /// <summary>Days in a row with a finished mission; streakDay is the last of them.</summary>
        public int dayStreak;
        public string streakDay = "";

        public List<string> unlockedCupSets = new();
        public string selectedCupSet = "";

        /// <summary>The app version that last asked for a Play review (this device only, never merged).</summary>
        public string reviewAsked = "";
    }

    /// <summary>
    /// Persistent per-player state: highscore per mode and the shell skins (GDD 6).
    /// Scores are compared on the uncapped total, so a 1 050 run beats a 999 one
    /// even though the counter showed 050 at the end.
    /// </summary>
    public sealed class ProfileService
    {
        readonly IProfileStore _store;
        readonly ProfileData _data;

        public ProfileService(IProfileStore store)
        {
            _store = store;
            _data = Parse(store.Load());
        }

        public event Action Changed;

        public int Best(GameMode mode) => _data.bestScores[(int)mode];

        public int ShiftsPlayed => _data.shiftsPlayed;
        public int CupsCaught => _data.cupsCaught;
        public int LongestStreak => _data.longestStreak;
        public int HighestLevel => _data.highestLevel;

        public int TipsCollected => _data.tipsCollected;
        public int GoldenCaught => _data.goldenCaught;

        public void RecordShift(int cups, int streak, int level, int tips = 0, int golden = 0)
        {
            _data.shiftsPlayed++;
            _data.cupsCaught += Math.Max(0, cups);
            _data.longestStreak = Math.Max(_data.longestStreak, streak);
            _data.highestLevel = Math.Max(_data.highestLevel, level);
            _data.tipsCollected += Math.Max(0, tips);
            _data.goldenCaught += Math.Max(0, golden);
            Persist();
        }

        // ------------------------------------------------------------------ daily missions, cup sets (1.3.0)

        public int MissionsDone => _data.missionsDone;

        public int MissionProgress(string day, int index) => _data.missionDay == day ? _data.missionProgress[index] : 0;

        /// <summary>Days in a row with a finished mission, 0 once a day was skipped.</summary>
        public int DayStreak(string today) => DailyMissions.LiveStreak(_data.streakDay, _data.dayStreak, today);

        /// <summary>
        /// Counts a finished shift towards the day's missions. Returns how many it finished;
        /// `newSets` gets the cup sets that earned (`winter`: the player's local season).
        /// </summary>
        public int AdvanceMissions(string day, in ShiftTally shift, bool winter, List<string> newSets)
        {
            if (_data.missionDay != day)
            {
                _data.missionDay = day;
                Array.Clear(_data.missionProgress, 0, _data.missionProgress.Length);
            }

            Mission[] missions = DailyMissions.For(day);
            int finished = 0;
            for (int i = 0; i < missions.Length; i++)
            {
                int after = DailyMissions.Advance(missions[i], _data.missionProgress[i], shift);
                if (after == _data.missionProgress[i])
                    continue;

                _data.missionProgress[i] = after;
                if (after >= missions[i].Target)
                    finished++;
            }

            if (finished > 0)
            {
                _data.missionsDone += finished;
                _data.dayStreak = DailyMissions.Streak(_data.streakDay, _data.dayStreak, day);
                _data.streakDay = day;
            }

            UnlockEarnedCupSets(DayStreak(day), winter, newSets);
            Persist();
            return finished;
        }

        readonly List<string> _earned = new();

        bool UnlockEarnedCupSets(int streak, bool winter, List<string> newSets = null)
        {
            newSets?.Clear();
            CupSetCatalog.Earned(_data.missionsDone, streak, winter, _earned);
            bool any = false;
            foreach (string id in _earned)
            {
                if (IsCupSetUnlocked(id))
                    continue;

                _data.unlockedCupSets.Add(id);
                newSets?.Add(id);
                any = true;
            }

            return any;
        }

        public bool IsCupSetUnlocked(string id) => id == CupSetCatalog.DefaultId || _data.unlockedCupSets.Contains(id);

        public bool AllCupSetsUnlocked => _data.unlockedCupSets.Count >= CupSetCatalog.All.Count - 1;

        public string SelectedCupSet =>
            IsCupSetUnlocked(_data.selectedCupSet) && CupSetCatalog.IndexOf(_data.selectedCupSet) >= 0
                ? _data.selectedCupSet
                : CupSetCatalog.DefaultId;

        /// <summary>Cycles to the next unlocked cup set in catalogue order.</summary>
        public string SelectNextCupSet()
        {
            IReadOnlyList<CupSet> all = CupSetCatalog.All;
            int start = CupSetCatalog.IndexOf(SelectedCupSet);
            for (int step = 1; step < all.Count; step++)
            {
                string candidate = all[(start + step) % all.Count].Id;
                if (IsCupSetUnlocked(candidate))
                {
                    _data.selectedCupSet = candidate;
                    Persist();
                    break;
                }
            }

            return SelectedCupSet;
        }

        /// <summary>Play's review card: from the fifth shift on, once per app version.</summary>
        public bool ReviewDue(string version) => _data.shiftsPlayed >= 5 && _data.reviewAsked != version;

        public void MarkReviewAsked(string version)
        {
            _data.reviewAsked = version;
            Persist();
        }

        public bool DailyDone(string day) => _data.dailyDate == day;

        public int DailyScore(string day) => DailyDone(day) ? _data.dailyScore : 0;

        /// <summary>True for the day's first (scored) attempt; later ones the same day are practice.</summary>
        public bool TryRecordDaily(string day, int score)
        {
            if (DailyDone(day))
                return false;

            _data.dailyDate = day;
            _data.dailyScore = score;
            Persist();
            return true;
        }

        public bool TutorialDone => _data.tutorialDone || Array.Exists(_data.bestScores, s => s > 0);

        public void MarkTutorialDone()
        {
            if (_data.tutorialDone)
                return;

            _data.tutorialDone = true;
            Persist();
        }

        public GameMode SelectedMode =>
            _data.selectedMode >= 0 && _data.selectedMode < GameModeExtensions.Count
                ? (GameMode)_data.selectedMode
                : GameMode.A;

        public void SelectMode(GameMode mode)
        {
            if (mode == SelectedMode)
                return;

            _data.selectedMode = (int)mode;
            Persist();
        }

        /// <summary>Length of the local score list, per mode.</summary>
        public const int TopScoreCount = 10;

        /// <summary>Records a finished round; true when it set a new record.</summary>
        public bool SubmitScore(GameMode mode, int totalScore) => SubmitScore(mode, totalScore, DateTime.Now, out _);

        /// <summary>
        /// Records a finished round on the record and the local top list. `rank` is its place
        /// on the list (1 = best), or 0 when it did not make the list. Returns true on a new record.
        /// A zero-point shift is not worth a line.
        /// </summary>
        public bool SubmitScore(GameMode mode, int totalScore, DateTime when, out int rank)
        {
            rank = 0;
            bool record = totalScore > Best(mode);
            if (record)
                _data.bestScores[(int)mode] = totalScore;

            if (totalScore > 0)
                rank = InsertTopScore(new ScoreEntry(mode, totalScore, when));

            if (record || rank > 0)
                Persist();
            return record;
        }

        /// <summary>The mode's list, best first.</summary>
        public IReadOnlyList<ScoreEntry> TopScores(GameMode mode)
        {
            var list = new List<ScoreEntry>(TopScoreCount);
            foreach (ScoreEntry entry in _data.topScores)
            {
                if (entry.mode == (int)mode)
                    list.Add(entry);
            }

            return list;
        }

        /// <summary>Keeps the list sorted (ties: the older shift stays ahead) and trimmed per mode.</summary>
        int InsertTopScore(ScoreEntry entry)
        {
            int rank = 1;
            int at = _data.topScores.Count;
            for (int i = 0; i < _data.topScores.Count; i++)
            {
                ScoreEntry other = _data.topScores[i];
                if (other.mode != entry.mode)
                    continue;

                if (other.score >= entry.score)
                {
                    rank++;
                    continue;
                }

                at = i;
                break;
            }

            if (rank > TopScoreCount)
                return 0;

            _data.topScores.Insert(at, entry);
            TrimTopScores(entry.mode);
            return rank;
        }

        void TrimTopScores(int mode)
        {
            int kept = 0;
            for (int i = 0; i < _data.topScores.Count; i++)
            {
                if (_data.topScores[i].mode != mode)
                    continue;

                if (++kept > TopScoreCount)
                    _data.topScores.RemoveAt(i--);
            }
        }

        public bool IsUnlocked(string skinId) =>
            SkinCatalog.IsDefault(skinId) || _data.unlockedSkins.Contains(skinId);

        /// <summary>True the first time a skin is unlocked, so the caller can celebrate once.</summary>
        public bool Unlock(string skinId)
        {
            if (IsUnlocked(skinId))
                return false;

            _data.unlockedSkins.Add(skinId);
            Persist();
            return true;
        }

        public string SelectedSkin =>
            IsUnlocked(_data.selectedSkin) && SkinCatalog.TryGet(_data.selectedSkin, out _)
                ? _data.selectedSkin
                : SkinCatalog.DefaultId;

        public void SelectSkin(string skinId)
        {
            if (!IsUnlocked(skinId) || skinId == _data.selectedSkin)
                return;

            _data.selectedSkin = skinId;
            Persist();
        }

        /// <summary>Cycles to the next unlocked skin in catalogue order.</summary>
        public string SelectNextSkin()
        {
            IReadOnlyList<Skin> all = SkinCatalog.All;
            int start = SkinCatalog.IndexOf(SelectedSkin);

            for (int step = 1; step <= all.Count; step++)
            {
                string candidate = all[(start + step) % all.Count].Id;
                if (IsUnlocked(candidate))
                {
                    SelectSkin(candidate);
                    break;
                }
            }

            return SelectedSkin;
        }

        /// <summary>The profile as saved, for the Play Games cloud copy.</summary>
        public string Json => JsonUtility.ToJson(_data);

        /// <summary>
        /// Folds another copy of the profile (the Play Games cloud save) into this one: records
        /// keep the higher score, the score lists and the skins are joined. The selected mode and
        /// skin stay this device's. True when anything changed here (it is then saved).
        /// </summary>
        public bool Merge(string json)
        {
            if (string.IsNullOrEmpty(json))
                return false;

            ProfileData other = Parse(json);
            bool changed = false;

            for (int mode = 0; mode < GameModeExtensions.Count; mode++)
            {
                if (other.bestScores[mode] > _data.bestScores[mode])
                {
                    _data.bestScores[mode] = other.bestScores[mode];
                    changed = true;
                }
            }

            // shortcut: two real shifts with the same score on the same day count as one; entries carry no id
            foreach (ScoreEntry entry in other.topScores)
            {
                bool known = _data.topScores.Exists(e => e.mode == entry.mode && e.score == entry.score && e.date == entry.date);
                if (!known && entry.score > 0 && InsertTopScore(entry) > 0)
                    changed = true;
            }

            // shortcut: totals merge as max, not sum (both copies already hold the shared past); a
            // player alternating two phones undercounts. Upgrade to per-device counters if that matters.
            changed |= TakeMax(ref _data.shiftsPlayed, other.shiftsPlayed);
            changed |= TakeMax(ref _data.cupsCaught, other.cupsCaught);
            changed |= TakeMax(ref _data.longestStreak, other.longestStreak);
            changed |= TakeMax(ref _data.highestLevel, other.highestLevel);
            changed |= TakeMax(ref _data.tipsCollected, other.tipsCollected);
            changed |= TakeMax(ref _data.goldenCaught, other.goldenCaught);
            changed |= TakeMax(ref _data.missionsDone, other.missionsDone);

            // The later day's missions win; the same day keeps the further progress of each.
            int missionDay = string.CompareOrdinal(other.missionDay, _data.missionDay);
            if (missionDay > 0)
            {
                _data.missionDay = other.missionDay;
                Array.Copy(other.missionProgress, _data.missionProgress, DailyMissions.PerDay);
                changed = true;
            }
            else if (missionDay == 0)
            {
                for (int i = 0; i < DailyMissions.PerDay; i++)
                    changed |= TakeMax(ref _data.missionProgress[i], other.missionProgress[i]);
            }

            int streakDay = string.CompareOrdinal(other.streakDay, _data.streakDay);
            if (streakDay > 0 || (streakDay == 0 && other.dayStreak > _data.dayStreak))
            {
                _data.streakDay = other.streakDay;
                _data.dayStreak = other.dayStreak;
                changed = true;
            }

            foreach (string set in other.unlockedCupSets)
            {
                if (CupSetCatalog.IndexOf(set) >= 0 && !IsCupSetUnlocked(set))
                {
                    _data.unlockedCupSets.Add(set);
                    changed = true;
                }
            }

            changed |= UnlockEarnedCupSets(0, false); // the merged mission count may pass a threshold

            // yyyy-MM-dd compares as text; the same day keeps the better of two "first" attempts.
            int day = string.CompareOrdinal(other.dailyDate ?? "", _data.dailyDate ?? "");
            if (day > 0 || (day == 0 && other.dailyScore > _data.dailyScore))
            {
                _data.dailyDate = other.dailyDate;
                _data.dailyScore = other.dailyScore;
                changed = true;
            }

            if (other.tutorialDone && !_data.tutorialDone)
            {
                _data.tutorialDone = true;
                changed = true;
            }

            foreach (string skin in other.unlockedSkins)
            {
                if (SkinCatalog.TryGet(skin, out _) && !IsUnlocked(skin))
                {
                    _data.unlockedSkins.Add(skin);
                    changed = true;
                }
            }

            if (changed)
                Persist();
            return changed;
        }

        static bool TakeMax(ref int mine, int theirs)
        {
            if (theirs <= mine)
                return false;

            mine = theirs;
            return true;
        }

        void Persist()
        {
            _store.Save(JsonUtility.ToJson(_data));
            Changed?.Invoke();
        }

        static ProfileData Parse(string json)
        {
            var data = new ProfileData();
            if (string.IsNullOrEmpty(json))
                return data;

            try
            {
                JsonUtility.FromJsonOverwrite(json, data);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[NightCafe] Profile JSON unreadable, starting fresh: {e.Message}");
                data = new ProfileData();
            }

            // A file written by a build with fewer modes must not throw on the new ones.
            if (data.bestScores == null || data.bestScores.Length != GameModeExtensions.Count)
                Array.Resize(ref data.bestScores, GameModeExtensions.Count);

            data.unlockedSkins ??= new List<string>();
            data.topScores ??= new List<ScoreEntry>();
            if (data.schemaVersion < ProfileData.CurrentSchema)
            {
                // A 1.0.0 profile only knew the records: they open the list, dated unknown.
                for (int mode = 0; mode < data.bestScores.Length; mode++)
                {
                    if (data.bestScores[mode] > 0 && !data.topScores.Exists(e => e.mode == mode))
                        data.topScores.Add(new ScoreEntry { mode = mode, score = data.bestScores[mode], date = "" });
                }

                data.schemaVersion = ProfileData.CurrentSchema;
            }
            data.selectedSkin ??= "";
            data.missionDay ??= "";
            data.streakDay ??= "";
            data.selectedCupSet ??= "";
            data.reviewAsked ??= "";
            data.unlockedCupSets ??= new List<string>();
            if (data.missionProgress == null || data.missionProgress.Length != DailyMissions.PerDay)
                Array.Resize(ref data.missionProgress, DailyMissions.PerDay);
            return data;
        }
    }
}
