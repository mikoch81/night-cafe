using System;
using System.Collections.Generic;
using NightCafe.Config;
using NightCafe.Core;
using NightCafe.Services;
using UnityEngine;

namespace NightCafe.Gameplay
{
    /// <summary>
    /// Owns the cup pool and drives <see cref="SpawnDirector"/> decisions (GDD 2.3).
    /// When a spawn is blocked by the on-screen limit it stays due and fires as soon as a slot frees.
    /// </summary>
    public sealed class LaneSpawner : MonoBehaviour, ILaneOccupancy
    {
        [SerializeField] CupController cupPrefab;
        [SerializeField] Transform cupRoot;
        [SerializeField] int poolWarmCount = 4;

        readonly List<CupController> _active = new(8);

        ModeConfig _config;
        LaneConfig _laneConfig;
        SpawnDirector _director;
        TempoService _tempo;
        CupPool _pool;
        float _nextSpawnAt;

        public bool SpawningEnabled { get; set; }

        /// <summary>Rush hour: this many cups more on screen than the tempo allows.</summary>
        public int ExtraCups { get; set; }

        /// <summary>Lanes that must not get a new cup right now (a broken ladder's); null = all open.</summary>
        public Func<int, bool> LaneClosed { get; set; }

        /// <summary>
        /// The terrible ten seconds: this lane's machine fires its own cups, faster and back to
        /// back, while the other lanes keep at most FrenzyOtherCups on screen; -1 = off.
        /// </summary>
        public int FrenzyLane { get; private set; } = -1;

        /// <summary>1.3.0: chance that an ordinary cup is golden (0 = never), and how much faster it slides.</summary>
        public float GoldenChance { get; set; }

        public float GoldenStepFactor { get; set; } = 1f;

        float _frenzyStepFactor = 1f;
        int _frenzyStepGap = 2;
        int _frenzyOtherCups = 1;
        bool _frenzyPrimed;     // the lane's ordinary cups have cleared: the fast ones never run into them

        public void StartFrenzy(int lane, float stepFactor, int stepGap, int otherCups)
        {
            FrenzyLane = lane;
            _frenzyStepFactor = stepFactor;
            _frenzyStepGap = Mathf.Max(1, stepGap);
            _frenzyOtherCups = Mathf.Max(0, otherCups);
            _frenzyPrimed = false;
        }

        public void StopFrenzy() => FrenzyLane = -1;

        /// <summary>Parent of the pooled cups; broken-cup FX must sit under the same transform.</summary>
        public Transform CupRoot => cupRoot;

        public event Action<CupController> CupReachedCatchPoint;

        /// <summary>A cup dropped off its rail end hit the floor (CupController.Drop).</summary>
        public event Action<CupController> CupLanded;

        /// <summary>Raised right after a cup starts down its rail, before its first frame - paint it here.</summary>
        public event Action<CupController> CupSpawned;

        public IReadOnlyList<CupController> ActiveCups => _active;

        public void Initialise(ModeConfig config, LaneConfig laneConfig, TempoService tempo, IRandom rng)
        {
            _config = config;
            _laneConfig = laneConfig;
            _tempo = tempo;
            _director = new SpawnDirector(config.Spawn, rng);
            _pool ??= new CupPool(cupPrefab, cupRoot, poolWarmCount);
        }

        public void BeginRound()
        {
            StopFrenzy();
            DespawnAll();
            _nextSpawnAt = Time.time + _director.FirstSpawnDelay;
            SpawningEnabled = true;
        }

        /// <summary>Re-arms the spawn clock after a breather so cups do not burst out at once (GDD 2.6).</summary>
        public void ResumeAfterBreather()
        {
            _nextSpawnAt = Time.time + _director.RollNextInterval(_tempo.StepTime);
            SpawningEnabled = true;
        }

        public void DespawnAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
                ReturnToPool(_active[i]);

            _active.Clear();
        }

        public void ReturnCup(CupController cup)
        {
            _active.Remove(cup);
            ReturnToPool(cup);
        }

        void Update()
        {
            if (!SpawningEnabled || _director == null)
                return;

            if (FrenzyLane >= 0)
                UpdateFrenzy();

            if (Time.time < _nextSpawnAt)
                return;

            if (FrenzyLane >= 0 && TotalActiveCups - CupsOnLane(FrenzyLane) >= _frenzyOtherCups)
                return; // the wild machine has the stage; the others wait their turn

            Func<int, bool> closed = FrenzyLane < 0 ? LaneClosed : l => l == FrenzyLane || (LaneClosed?.Invoke(l) ?? false);
            if (!_director.TryPickLane(this, _tempo.Level, ExtraCups, closed, out int lane))
                return; // Stay due; retry next frame once a slot frees up.

            Spawn(lane);

            // Accumulate from the scheduled time, not from now, so frame overshoot does not
            // stretch every interval. A spawn that was held back by the screen limit for longer
            // than a frame is a real delay though, and re-bases on the present.
            float basis = Mathf.Max(_nextSpawnAt, Time.time - Time.deltaTime);
            _nextSpawnAt = basis + _director.RollNextInterval(_tempo.StepTime);
        }

        /// <summary>The wild machine fires a new cup as soon as its last one is far enough down the rail.</summary>
        void UpdateFrenzy()
        {
            if (LaneClosed != null && LaneClosed(FrenzyLane))
                return;
            int onLane = CupsOnLane(FrenzyLane);
            if (!_frenzyPrimed)
            {
                if (onLane > 0)
                    return; // the machine builds up steam while the last ordinary cup slides off
                _frenzyPrimed = true;
            }
            if (onLane > 0 && NewestCupStep(FrenzyLane) < _frenzyStepGap)
                return;

            float factor = _frenzyStepFactor;
            Spawn(FrenzyLane, () => _tempo.StepTime * factor);
        }

        void Spawn(int lane)
        {
            // One golden cup at a time: a treat, not a second game.
            if (!_director.RollGolden(GoldenChance) || _active.Exists(c => c.Golden))
            {
                Spawn(lane, () => _tempo.StepTime);
                return;
            }

            float factor = GoldenStepFactor;
            Spawn(lane, () => _tempo.StepTime * factor, golden: true);
        }

        void Spawn(int lane, Func<float> stepTime, bool golden = false)
        {
            CupController cup = _pool.Rent();
            cup.ReachedCatchPoint += OnCupReachedCatchPoint;
            cup.Landed += OnCupLanded;
            cup.transform.localScale = Vector3.one * _laneConfig.cupScale;
            cup.Launch(lane, _laneConfig.GetSteps(lane), stepTime, _laneConfig.cupTiltDegrees);
            _active.Add(cup);
            CupSpawned?.Invoke(cup);
            if (golden)
                cup.Gild(); // after the mode's paint, so the gold wins
        }

        void OnCupReachedCatchPoint(CupController cup)
        {
            CupReachedCatchPoint?.Invoke(cup);
        }

        void OnCupLanded(CupController cup)
        {
            CupLanded?.Invoke(cup);
        }

        void ReturnToPool(CupController cup)
        {
            cup.ReachedCatchPoint -= OnCupReachedCatchPoint;
            cup.Landed -= OnCupLanded;
            _pool.Return(cup);
        }

        // A cup falling to the floor is out of play: it neither holds a lane slot nor counts
        // towards the on-screen limit, so a miss does not also delay the next spawn.
        public int TotalActiveCups
        {
            get
            {
                int count = 0;
                for (int i = 0; i < _active.Count; i++)
                {
                    if (!_active[i].IsFalling)
                        count++;
                }

                return count;
            }
        }

        public int CupsOnLane(int laneIndex)
        {
            int count = 0;
            for (int i = 0; i < _active.Count; i++)
            {
                if (_active[i].Lane == laneIndex && !_active[i].IsFalling)
                    count++;
            }

            return count;
        }

        public int NewestCupStep(int laneIndex)
        {
            int newest = int.MaxValue;
            for (int i = 0; i < _active.Count; i++)
            {
                CupController cup = _active[i];
                if (cup.Lane == laneIndex && !cup.IsFalling && cup.StepIndex < newest)
                    newest = cup.StepIndex;
            }

            return newest;
        }
    }
}
