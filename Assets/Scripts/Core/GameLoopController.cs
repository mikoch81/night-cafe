using System.Collections.Generic;
using NightCafe.Audio;
using NightCafe.Config;
using NightCafe.Gameplay;
using NightCafe.InputLayer;
using NightCafe.Services;
using NightCafe.UI;
using UnityEngine;

namespace NightCafe.Core
{
    /// <summary>
    /// Scene root: builds the services, wires them together and runs the
    /// Title -> Playing -> Breather -> GameOver state machine, plus the attract demo
    /// that plays on an idle title screen. This is the only place that decides what a
    /// catch or a miss means.
    /// </summary>
    public sealed class GameLoopController : MonoBehaviour
    {
        [Header("Config")]
        [Tooltip("Indexed by GameMode: A, B.")]
        [SerializeField] ModeConfig[] modeConfigs = new ModeConfig[GameModeExtensions.Count];
        [SerializeField] LaneConfig laneConfig;
        [SerializeField] DeviceConfig deviceConfig;
        [SerializeField] AudioConfig audioConfig;

        [Header("Scene references")]
        [SerializeField] LaneSpawner spawner;
        [SerializeField] LaneInput laneInput;
        [SerializeField] PlayerPositionController barista;
        [SerializeField] HudView hud;
        [SerializeField] TimedSpriteFx[] brokenCupFx;

        [Header("Presentation")]
        [SerializeField] DeviceShellView deviceShell;
        [SerializeField] StainStripView stainStrip;
        [SerializeField] CatCrossingView cat;
        [SerializeField] OrderPanelView orderPanel;
        [SerializeField] ScreenStyleApplier styleApplier;
        [SerializeField] ScreenStyle artStyle;
        [SerializeField] PauseMenuView menu;
        [Tooltip("The two footstools: left (under LeftUp), right (under RightUp).")]
        [SerializeField] LadderView[] ladderViews = new LadderView[LadderService.Sides];
        [Tooltip("Miro's speech bubble: hints the first times, then jokes (review 2026-09-26).")]
        [SerializeField] SpeechBubbleView bubble;
        [Tooltip("Noir, the black cat who bumps the stools (review 2026-09-26).")]
        [SerializeField] BlackCatView blackCat;
        [Tooltip("Steam and shaking for the terrible ten seconds (level 5+).")]
        [SerializeField] SteamFx steam;
        [Tooltip("Seconds between the wild machine's shrieks while it lasts.")]
        [SerializeField] float frenzyShriekEvery = 2.2f;
        [SerializeField] FlashFx neonFlash;
        [SerializeField] FlashFx screenDim;
        [SerializeField] SpriteSequenceFx neonCat;
        [SerializeField] WindowLifeView windowLife; // 1.3.0: weather on the glass, the night moving on
        [SerializeField] SpriteRenderer tipCoin;    // 1.3.0: the tip a guest left at one of Miro's spots
        [SerializeField] ClockWidget clock;
        [SerializeField] TitleToggleView titleToggles;
        [SerializeField] AudioService audioService;
        [SerializeField] LcdPointer pointer;

        [Header("Platform")]
        [SerializeField] int targetFrameRate = 60;
        [SerializeField] float gameOverDimAlpha = 0.55f;

        [Header("A missed cup falls to the floor, then breaks (review 2026-09-26)")]
        [Tooltip("LCD units per second squared.")]
        [SerializeField] float cupFallGravity = 30f;
        [Tooltip("Sideways speed the cup keeps from its slide as it leaves the rail end.")]
        [SerializeField] float cupFallCarry = 1.5f;
        [SerializeField] float cupFallSpin = 420f;

        [Header("Café events (1.1.0)")]
        [Tooltip("How far below his slot Miro starts climbing an askew ladder, in LCD units.")]
        [SerializeField] float climbHeight = 1.0f;
        [SerializeField] float levelBannerSeconds = 1.8f;
        [Tooltip("Seconds a speech bubble line stays up; a two-line hint gets longer.")]
        [SerializeField] float bubbleSeconds = 2.4f;
        [SerializeField] float hintBubbleSeconds = 4.2f;
        [Tooltip("Paprika (ginger) and Noir (black) relative to Sablé's after-shift size.")]
        [SerializeField] float strayScale = 0.8f;
        [SerializeField] float bumperScale = 0.65f;

        readonly List<PilotCup> _pilotCups = new(8);
        readonly List<string> _unlocks = new(2);

        // Mode-independent
        SettingsService _settings;
        ProfileService _profile;
        HapticsService _haptics;
        BrewTimer _brew;
        CatCueService _catCue;
        AttractPilot _pilot;

        // Rebuilt whenever the lever flips
        GameMode _mode;
        ModeConfig _config;
        TempoService _tempo;
        ScoreService _score;
        PenaltyService _penalty;
        OrderService _orders;

        RoundStateMachine _flow;
        bool _rolledOver;
        bool _menuPausedRound; // the open menu is holding a live shift
        float _lastMopX = float.NegativeInfinity;

        // Levels and café events (rebuilt with the mode, like the balance services)
        readonly ShiftRandom _eventRng = new();
        readonly ShiftRandom _spawnRng = new(); // both seeded by the date for the daily challenge (1.2.0)
        readonly LadderChange[] _ladderChanges = new LadderChange[LadderService.Sides];
        ShiftEventDirector _events;
        LadderService _ladders;
        QuietSpellDirector _quiet;
        BaristaQuips _quips;
        int _level;
        bool _rush;
        float _rushLeft;
        bool _frenzy;           // the terrible ten seconds: one machine gone haywire
        float _frenzyLeft;
        float _frenzyShriek;
        ShiftEvent _pendingBump;    // Noir is on his way to a stool; the mishap lands with his shove
        int _pendingSide;
        bool _blackout;             // 1.3.0: the power is out; lightning shows the café for a moment
        float _blackoutLeft;
        float _blackoutNextFlash;
        float _blackoutReveal;      // 1 = lit (the lights just went, or lightning), 0 = dark
        TipJar _tips;
        LanePosition? _climbTarget; // Miro is on his way up an askew ladder: in no slot until he arrives
        float _climbLeft;

        public GameState State => _flow.State;

        /// <summary>True while the attract pilot is playing on the title screen (GDD 6).</summary>
        public bool IsDemo => _flow.IsDemo;

        public GameMode Mode => _mode;

        void Awake()
        {
            Application.targetFrameRate = targetFrameRate;
            QualitySettings.vSyncCount = 0;

            VerifyFxSharesCupSpace();

            _settings = new SettingsService(new PlayerPrefsSettingsStore(), Loc.FromSystem(Application.systemLanguage));
            Loc.Set(_settings.Language);
            _profile = new ProfileService(FileProfileStore.Default());
            _haptics = new HapticsService(HapticsService.CreateBackend(), _settings);
            _brew = new BrewTimer(deviceConfig.brewTimerMaxMinutes);
            if (clock != null)
                clock.Initialise(_brew, () => Time.unscaledTimeAsDouble, deviceConfig.clockHitSize);
            _catCue = new CatCueService(audioConfig.meowChance, new UnityRandom());
            _pilot = new AttractPilot(new UnityRandom(), deviceConfig.pilotReactionSeconds,
                deviceConfig.pilotFumbleChance, LaneConfig.StepsPerLane - 1);
            _flow = new RoundStateMachine(new RoundTimings(
                deviceConfig.attractDelay, deviceConfig.attractMaxDuration,
                deviceConfig.gameOverIdleSeconds, deviceConfig.gameOverRestartLockout));

            _settings.Changed += OnSettingsChanged;
            _profile.Changed += OnProfileChanged;

            spawner.CupReachedCatchPoint += ResolveCup;
            spawner.CupLanded += BreakCup;
            spawner.CupSpawned += PaintCup;

            barista.Initialise(laneConfig);
            audioService.Initialise(_settings);
            titleToggles.Initialise(_settings, _profile, OnlineScores.Backend.Available);
            cat.CrossingStarted += OnCatCrossingStarted;
            if (blackCat != null)
            {
                blackCat.Bumped += OnNoirBumped;
                blackCat.DecideShove = OnNoirArrived;
            }

            laneInput.Pressed += OnPressed;

            ConfigureMode(_profile.SelectedMode);
            ApplySkin();
            ApplyCupSet();
            ApplyScreenStyle();
            hud.Relocalize();
        }

        /// <summary>GDD 5.2: the painted diorama, the one screen style since RETRO was dropped.</summary>
        public ScreenStyle EffectiveStyle => artStyle;

        void ApplyScreenStyle()
        {
            if (styleApplier != null)
                styleApplier.Apply(EffectiveStyle);
            if (audioService != null)
                audioService.SetSoundSet(EffectiveStyle != null ? EffectiveStyle.sounds : null);

            // Paprika, the ginger stray, lounges on the stools; Noir bumps them. Without their art
            // Sablé stands in (her after-shift curl on the seat, her walking frames for the rest).
            ScreenStyle style = EffectiveStyle;
            if (style != null)
            {
                float catSize = laneConfig.catScale * style.catScale;
                bool stray = style.strayLounge != null;
                foreach (LadderView view in ladderViews)
                {
                    if (view == null)
                        continue;
                    if (stray)
                        view.SetCat(style.strayLounge, style.strayTrotA, style.strayTrotB, style.strayLeap,
                            catSize * strayScale, catSize * strayScale);
                    else
                        view.SetCat(style.catAsleepA, style.catA, style.catB, null, catSize * 0.55f, catSize * 0.8f);
                    view.SetBroken(style.stepBroken);
                }

                if (blackCat != null)
                {
                    bool noir = style.bumperWalkA != null;
                    blackCat.SetFrames(noir ? style.bumperWalkA : style.catA, noir ? style.bumperWalkB : style.catB,
                        noir ? style.bumperBump : style.catA, noir ? style.bumperRear : null,
                        noir ? style.bumperTailA : null, noir ? style.bumperTailB : null, catSize * bumperScale);
                }
            }

            // The applier parks Miro back on his lane slot; on the title he belongs at the counter.
            if (_flow != null && State == GameState.Title)
                PresentTitleBarista();
        }

        void Start()
        {
            // Stage 3: signs in to Play Games in the background if the player already uses it.
            if (OnlineScores.Backend.Available)
                OnlineScores.Backend.SignInSilently(ok =>
                {
                    if (ok)
                        SyncCloudProfile();
                });
            EnterTitle();

            // 1.3.1: the café wakes up at launch: dark, the bar neon flickers, then the lights click on.
            _introLeft = IntroSeconds;
            screenDim.Hold(BlackoutDark);
            neonFlash.Blink(3, 0.3f);
        }

        const float IntroSeconds = 1.6f;
        const float IntroLightsAt = 0.6f; // seconds before the end: the switch clicks and the dark lifts
        float _introLeft;

        void UpdateIntro(float dt)
        {
            if (State != GameState.Title) // a press started the shift (or the demo did): its reset cleared the dim
            {
                _introLeft = 0f;
                return;
            }

            bool wasDark = _introLeft > IntroLightsAt;
            _introLeft -= dt;
            if (wasDark && _introLeft <= IntroLightsAt)
                audioService.Play(GameSfx.LeverClick);
            if (_introLeft <= 0f)
                screenDim.Clear();
            else
                screenDim.Hold(BlackoutDark * Mathf.Clamp01(_introLeft / IntroLightsAt));
        }

        /// <summary>1.1.1: joins the Play Games copy of the profile into this one, then saves the result back.</summary>
        void SyncCloudProfile()
        {
            OnlineScores.Backend.LoadProfile(json =>
            {
                if (_profile == null)
                    return;

                // a change saves itself through OnProfileChanged; otherwise only a cloud copy behind this one is written
                if (!_profile.Merge(json) && json != _profile.Json)
                    OnlineScores.Backend.SaveProfile(_profile.Json);

                // 1.2.0: records set while signed out reach the leaderboards now (Play keeps the higher one),
                // and so do the score achievements they earned.
                for (int mode = 0; mode < GameModeExtensions.Count; mode++)
                {
                    int best = _profile.Best((GameMode)mode);
                    OnlineScores.Backend.Submit((GameMode)mode, best);
                    if (best <= 0)
                        continue;
                    OnlineScores.Backend.Unlock(Award.FirstShift);
                    Awards.ForScore(best, (GameMode)mode == GameMode.B, _awardScratch);
                    foreach (Award award in _awardScratch)
                        OnlineScores.Backend.Unlock(award);
                }
            });
        }

        /// <summary>
        /// ResolveCup hands a cup's localPosition straight to TimedSpriteFx.Show, which writes it
        /// back as a localPosition. That is only correct while both roots share one parent space -
        /// otherwise broken cups quietly appear in the wrong place, with no error anywhere.
        /// </summary>
        void VerifyFxSharesCupSpace()
        {
            if (brokenCupFx == null || brokenCupFx.Length == 0 || spawner.CupRoot == null)
                return;

            Transform fxRoot = brokenCupFx[0].transform.parent;
            if (fxRoot == null)
                return;

            bool sameParent = fxRoot.parent == spawner.CupRoot.parent;
            bool identity = fxRoot.localPosition == Vector3.zero
                            && spawner.CupRoot.localPosition == Vector3.zero
                            && fxRoot.localScale == Vector3.one
                            && spawner.CupRoot.localScale == Vector3.one;

            if (!sameParent || !identity)
                Debug.LogError("[NightCafe] CupPoolRoot and FX must be identity siblings, " +
                               "otherwise broken cups land away from the cup that broke.");
        }

        void OnDestroy()
        {
            DetachModeServices();

            if (_settings != null)
                _settings.Changed -= OnSettingsChanged;

            if (_profile != null)
                _profile.Changed -= OnProfileChanged;

            if (spawner != null)
            {
                spawner.CupReachedCatchPoint -= ResolveCup;
                spawner.CupLanded -= BreakCup;
                spawner.CupSpawned -= PaintCup;
            }

            Time.timeScale = 1f; // never leave the editor frozen behind a menu

            if (cat != null)
                cat.CrossingStarted -= OnCatCrossingStarted;
            if (blackCat != null)
                blackCat.Bumped -= OnNoirBumped;

            if (laneInput != null)
                laneInput.Pressed -= OnPressed;
        }

        // ------------------------------------------------------------------ modes

        /// <summary>
        /// Every balance service is built from the mode's config, so flipping the lever means
        /// rebuilding them rather than poking numbers into live objects.
        /// </summary>
        void ConfigureMode(GameMode mode)
        {
            DetachModeServices();

            _mode = mode;
            _config = modeConfigs[(int)mode];

            _tempo = new TempoService(_config.Tempo);
            _score = new ScoreService(_config.Score);
            _penalty = new PenaltyService(_config.maxStains);
            _orders = new OrderService(_config.Orders, new UnityRandom());
            _events = new ShiftEventDirector(_config.Events, _eventRng);
            _ladders = new LadderService(_config.Events);
            _quiet = new QuietSpellDirector(_config.Events, _eventRng);
            _tips = new TipJar(_config.tipGapMin, _config.tipGapMax, _config.tipStaySeconds, _eventRng);
            _quips ??= new BaristaQuips(_eventRng);
            spawner.LaneClosed = lane => _ladders.LaneClosed(lane);

            _score.ScoreChanged += hud.SetScore;
            _score.ScoreChanged += OnScoreChanged;
            _score.MercyTriggered += OnMercyTriggered;
            _score.BreatherTriggered += OnBreatherTriggered;
            _score.ComboBonusAwarded += OnComboBonusAwarded;
            _score.RolloverOccurred += OnRolloverOccurred;
            _penalty.StainsChanged += stainStrip.SetStains;
            _penalty.GameOverTriggered += OnGameOverTriggered;
            _orders.OrderChanged += OnOrderChanged;

            spawner.Initialise(_config, laneConfig, _tempo, _spawnRng);

            hud.SetMode(mode);
            hud.SetBest(_profile.Best(mode));
            deviceShell.SetMode(mode);
        }

        void DetachModeServices()
        {
            if (_score != null)
            {
                _score.ScoreChanged -= hud.SetScore;
                _score.ScoreChanged -= OnScoreChanged;
                _score.MercyTriggered -= OnMercyTriggered;
                _score.BreatherTriggered -= OnBreatherTriggered;
                _score.ComboBonusAwarded -= OnComboBonusAwarded;
                _score.RolloverOccurred -= OnRolloverOccurred;
            }

            if (_penalty != null)
            {
                _penalty.StainsChanged -= stainStrip.SetStains;
                _penalty.GameOverTriggered -= OnGameOverTriggered;
            }

            if (_orders != null)
                _orders.OrderChanged -= OnOrderChanged;
        }

        void FlipMode()
        {
            GameMode next = _mode.Next();
            _profile.SelectMode(next);
            ConfigureMode(next);
            ResetRoundState();
            audioService.Play(GameSfx.LeverClick);
            _haptics.OneShot(audioConfig.catchHapticMs);
        }

        // ------------------------------------------------------------------ frame

        // 1.2.0 feedback
        readonly List<Award> _awardScratch = new();

        /// <summary>A Play Games achievement for a live shift (never for the demo's autopilot).</summary>
        void Grant(Award award)
        {
            if (!IsDemo)
                OnlineScores.Backend.Unlock(award);
        }

        /// <summary>Google's achievements screen; asks to sign in first, like the leaderboard.</summary>
        void ShowAwards()
        {
            IOnlineScores online = OnlineScores.Backend;
            if (!online.Available)
                return;

            if (online.SignedIn)
            {
                online.ShowAwards();
                return;
            }

            online.SignIn(ok =>
            {
                if (!ok)
                    return;

                online.ShowAwards();
                SyncCloudProfile();
            });
        }
        const float BlackoutDark = 0.84f;
        static readonly Vector2 TipOffset = new(0f, -0.35f);
        const float EventPoseSeconds = 0.6f; // 1.3.0: Miro's reach, cheer and flinch
        Sprite _plainCoin;
        int _shiftTips;
        int _shiftGolden;
        int _shiftShooed;
        int _shiftRepaired;
        int _shiftBlackouts;
        int _blackoutStains;
        int _shareScore;
        readonly List<string> _newCupSets = new();

        const float ShakeSeconds = 0.15f;
        const float ShakeAmplitude = 0.06f;
        float _shakeLeft;
        float _shakeStrength;
        Vector3 _cameraHome;
        bool _bonusJustNow;

        void Update()
        {
            float dt = Time.deltaTime;

            // The brew timer is a kitchen gadget, not a game system: it rings in any state.
            if (_brew != null && _brew.Tick(Time.unscaledTimeAsDouble))
            {
                audioService.Play(GameSfx.BrewAlarm);
                _haptics.Pattern(HapticPatterns.Pulses(
                    audioConfig.gameOverHapticPulses, audioConfig.gameOverHapticMs, audioConfig.gameOverHapticGapMs));
            }

            RoundTransition transition = _flow.Tick(Time.time);
            if (transition != RoundTransition.None)
            {
                Apply(transition);
                return;
            }

            if (_introLeft > 0f)
                UpdateIntro(dt);

            if (State is GameState.Playing or GameState.Breather)
            {
                _orders.Tick(dt);
                SweepBrokenCups();
                if (IsDemo)
                    UpdateDemo(dt);
                else
                    UpdateShift(dt);
            }
        }

        /// <summary>Carries out what the flow decided; the flow is told once the state is really in place.</summary>
        void Apply(RoundTransition transition)
        {
            switch (transition)
            {
                case RoundTransition.EnterTitle:
                    EnterTitle();
                    break;
                case RoundTransition.EnterDemo:
                    EnterDemo();
                    break;
                case RoundTransition.StartRound:
                    StartRound();
                    break;
                case RoundTransition.EnterGameOver:
                    EnterGameOver();
                    break;
                case RoundTransition.ResumePlaying:
                    _flow.ResumedPlaying();
                    spawner.ResumeAfterBreather();
                    break;
            }
        }

        void UpdateDemo(float dt)
        {
            _pilotCups.Clear();
            IReadOnlyList<CupController> cups = spawner.ActiveCups;
            for (int i = 0; i < cups.Count; i++)
            {
                if (!cups[i].IsFalling) // already missed, nothing left to decide
                    _pilotCups.Add(new PilotCup(cups[i].Serial, cups[i].Lane, cups[i].StepIndex, _orders.IsWanted(cups[i].Colour)));
            }

            int lane = _pilot.Decide(_pilotCups, (int)barista.Current, dt);
            if (lane < 0)
                return;

            var position = (LanePosition)lane;
            deviceShell.Press(position);
            barista.MoveTo(position);
        }

        // ------------------------------------------------------------------ input

        /// <summary>
        /// The single entry point for a press. Where it goes depends only on the state, so there
        /// is no "was this tap already consumed" bookkeeping across events to get out of sync.
        /// A touch moves Miro only when it lands on a cap (review 2026-09-26: the old screen
        /// quadrants fired from anywhere on the phone).
        /// </summary>
        void OnPressed(Press press)
        {
            press = ResolveDeviceButton(press, out bool menuButton);

            if (menuButton)
            {
                if (menu.IsOpen)
                    CloseMenu();
                else
                    OpenMenu();
                return;
            }

            if (menu.IsOpen)
            {
                HandleMenuTap(press);
                return;
            }

            if (press.Lane.HasValue)
                deviceShell.Press(press.Lane.Value);

            if (State == GameState.GameOver && press.HasScreenPosition && pointer != null
                && pointer.TryLcdPoint(press.ScreenPosition, out Vector3 onCard) && hud.ShareHit(onCard))
            {
                audioService.Play(GameSfx.LeverClick);
                AndroidSheets.Share(Loc.F(Txt.ShareText, _shareScore, AndroidSheets.StoreLink));
                return;
            }

            // On the result screen the lever still flips the mode, and takes you to the title in it.
            if (State == GameState.GameOver && LeverPressed(press))
            {
                FlipMode();
                Apply(RoundTransition.EnterTitle);
                return;
            }

            // The toggles hide during the demo, but the lever is still there to be flipped.
            bool consumed = (_flow.TitleUiActive || _flow.IsDemo) && TitleScreenConsumed(press);
            Apply(_flow.Press(Time.time, consumed));

            if (_flow.AcceptsLaneMoves && press.Lane.HasValue)
                MoveBarista(press.Lane.Value);
        }

        /// <summary>
        /// A lane press in a live shift. The lower slots are always a plain move; an upper slot
        /// asks its ladder first (1.1.0): a cat to shoo, a stool to set up, a slow climb, or
        /// nothing to stand on.
        /// </summary>
        void MoveBarista(LanePosition lane)
        {
            _climbTarget = null; // a new press changes his mind mid-climb
            if (!lane.IsUp())
            {
                barista.MoveTo(lane);
                return;
            }

            int side = LadderService.SideOf(lane);
            LadderPress press = _ladders.Press(side);
            switch (press)
            {
                case LadderPress.Move:
                    barista.MoveTo(lane);
                    break;
                case LadderPress.Climb:
                    if (barista.Current == lane)
                    {
                        barista.MoveTo(lane);
                        break;
                    }

                    _climbTarget = lane;
                    _climbLeft = _ladders.ClimbDelay;
                    barista.BeginClimb(lane, _ladders.ClimbDelay, climbHeight);
                    audioService.Play(GameSfx.LadderCreak);
                    break;
                case LadderPress.Blocked:
                    _haptics.OneShot(audioConfig.catchHapticMs);
                    barista.Shrug();
                    Say(Quip.LadderBlocked);
                    break;
                case LadderPress.Shoo:
                    // He steps to the foot of the stool and shoos her off, outwards.
                    GoToFootOf(side);
                    barista.Shoo(Outward(side));
                    ladderViews[side].ShooCat();
                    audioService.Play(GameSfx.CatHiss);
                    RenderLadder(side);
                    Say(Quip.CatShooed);
                    _shiftShooed++;
                    if (!IsDemo)
                        OnlineScores.Backend.Increment(Award.PaprikaShooed, 1);
                    break;
                case LadderPress.RepairStep:
                case LadderPress.Repaired:
                    GoToFootOf(side);
                    barista.Lift(-Outward(side)); // the stool lies inwards of him
                    audioService.Play(GameSfx.LadderKnock);
                    RenderLadder(side);
                    if (press == LadderPress.Repaired)
                    {
                        _shiftRepaired++;
                        Say(Quip.LadderRepaired);
                    }
                    break;
            }
        }

        /// <summary>Shooing and lifting are done from the floor next to the stool: that side's lower slot.</summary>
        void GoToFootOf(int side)
        {
            LanePosition foot = LadderService.LowerLane(side);
            if (barista.Current != foot)
                barista.MoveTo(foot);
        }

        /// <summary>-1 for the left stool, +1 for the right: where a knocked-over stool lies and a shooed cat flies.</summary>
        static float Outward(int side) => side == 0 ? -1f : 1f;

        /// <summary>Miro says something about the moment - in a live shift only, not in the demo.</summary>
        void Say(Quip quip)
        {
            if (bubble == null || _flow.IsDemo || State is not (GameState.Playing or GameState.Breather))
                return;

            string line = _quips.Line(quip);
            bubble.Say(line, line.Contains("\n") ? hintBubbleSeconds : bubbleSeconds);
        }

        // ------------------------------------------------------------------ café events (1.1.0)

        /// <summary>The side whose upper slot Miro stands on, or -1 (down below, or mid-climb).</summary>
        int BaristaUpSide() =>
            !_climbTarget.HasValue && barista.Current.IsUp() ? LadderService.SideOf(barista.Current) : -1;

        /// <summary>Climbs, ladders, the rush clock and the event director, in live play only.</summary>
        void UpdateShift(float dt)
        {
            if (_tutorial)
                UpdateTutorial();
            UpdateMissions();
            if (_climbTarget.HasValue)
            {
                _climbLeft -= dt;
                if (_climbLeft <= 0f)
                {
                    barista.MoveTo(_climbTarget.Value);
                    _climbTarget = null;
                }
            }

            _ladders.Tick(dt, BaristaUpSide(), _ladderChanges);
            for (int side = 0; side < LadderService.Sides; side++)
            {
                if (_ladderChanges[side] == LadderChange.None)
                    continue;

                if (_ladderChanges[side] == LadderChange.Broke)
                    LadderBrokeUnderBarista(side);
                else if (_ladderChanges[side] == LadderChange.CatLeft)
                    Say(Quip.CatLeft);
                RenderLadder(side);
            }

            if (_rush)
            {
                _rushLeft -= dt;
                hud.SetRushCountdown(Mathf.Max(0, Mathf.CeilToInt(_rushLeft)));
                if (_rushLeft <= 0f)
                    EndRush();
            }

            if (_frenzy)
                UpdateFrenzy(dt);

            if (_blackout)
                UpdateBlackout(dt);

            UpdateQuietSpell();
            UpdateTips(dt);

            if (State == GameState.Playing)
                StartEvent(_events.Tick(dt, _level, _ladders.AnyActive || _pendingBump != ShiftEvent.None, _rush,
                    _quiet.Active, BaristaUpSide() >= 0, _frenzy, _blackout));
        }

        /// <summary>
        /// 1.3.0 blackout (level 6+): the lights go out for a few seconds. The café stays just
        /// visible, and every couple of seconds lightning shows it clearly for a moment.
        /// </summary>
        void StartBlackout()
        {
            _blackout = true;
            _blackoutStains = _penalty.Stains;
            _blackoutLeft = _config.blackoutSeconds;
            _blackoutReveal = 1f;
            _blackoutNextFlash = 2f;
            if (windowLife != null)
                windowLife.Lightning();
            audioService.Play(GameSfx.Thunder);
            audioService.Play(GameSfx.CatHiss);
            cat.Bolt(); // startled by the strike; cosmetic, no stain is wiped
            _haptics.Pattern(HapticPatterns.Pulses(2, audioConfig.missHapticMs, 60));
            hud.SetCountdown(Txt.Blackout, Mathf.CeilToInt(_blackoutLeft));
            Say(Quip.BlackoutStart);
            barista.ShowFlinchPose(EventPoseSeconds);
        }

        void UpdateBlackout(float dt)
        {
            _blackoutLeft -= dt;
            _blackoutReveal = Mathf.MoveTowards(_blackoutReveal, 0f, dt / 0.7f);
            _blackoutNextFlash -= dt;
            if (_blackoutNextFlash <= 0f)
            {
                _blackoutNextFlash = Random.Range(1.8f, 2.6f); // cosmetic timing: not the shift's seeded dice
                _blackoutReveal = 1f;
                if (windowLife != null)
                    windowLife.Lightning();
            }

            screenDim.Hold(Mathf.Lerp(BlackoutDark, 0.15f, _blackoutReveal));
            hud.SetCountdown(Txt.Blackout, Mathf.Max(0, Mathf.CeilToInt(_blackoutLeft)));
            if (_blackoutLeft <= 0f)
                EndBlackout();
        }

        void EndBlackout()
        {
            if (!_blackout)
                return;

            if (_blackoutLeft <= 0f) // sat out to the end, not cut short by the end of the shift
            {
                _shiftBlackouts++;
                if (_penalty.Stains <= _blackoutStains)
                    Grant(Award.LightsOut);
            }

            Say(Quip.BlackoutEnd); // quiet after the shift: Say only talks in live play
            _blackout = false;
            screenDim.Clear();
            hud.SetCountdown(Txt.Blackout, -1);
            _events.BlackoutEnded();
        }

        /// <summary>1.3.0: a tip waits at one of Miro's spots; standing there picks it up.</summary>
        void UpdateTips(float dt)
        {
            if (tipCoin == null || _tips == null || IsDemo || _tutorial || State != GameState.Playing
                || (_level < _config.tipFromLevel && _tips.Lane < 0))
                return;

            int baristaLane = _climbTarget.HasValue ? -1 : (int)barista.Current;
            switch (_tips.Tick(dt, baristaLane))
            {
                case TipChange.Appeared:
                    tipCoin.transform.localPosition = laneConfig.GetBaristaSlot((LanePosition)_tips.Lane) + TipOffset;
                    _plainCoin ??= tipCoin.sprite;
                    tipCoin.sprite = EffectiveStyle != null && EffectiveStyle.tipCoin != null ? EffectiveStyle.tipCoin : _plainCoin;
                    tipCoin.enabled = true;
                    break;
                case TipChange.Collected:
                    tipCoin.enabled = false;
                    _score.AddBonus(_config.tipPoints);
                    hud.Pop(tipCoin.transform.position, Loc.F(Txt.TipPop, _config.tipPoints), false);
                    audioService.Play(GameSfx.ComboBonus);
                    _haptics.OneShot(audioConfig.catchHapticMs);
                    _shiftTips++;
                    barista.ShowCoinPose(EventPoseSeconds);
                    break;
                case TipChange.Left:
                    tipCoin.enabled = false;
                    break;
            }

            if (tipCoin.enabled) // a slow shimmer, so it reads as something to grab
                tipCoin.transform.localScale = Vector3.one * (0.5f + 0.08f * Mathf.Sin(Time.time * 6f));
        }

        /// <summary>
        /// The terrible ten seconds (level 5+, review 2026-09-26: "some testers miss the thrill"):
        /// one machine, picked at random, steams and shakes and fires its cups back to back at
        /// nearly twice the speed; the other three keep a single cup between them.
        /// </summary>
        void StartFrenzy()
        {
            int lane = PickFrenzyLane();
            if (lane < 0)
                return;

            _frenzy = true;
            _frenzyLeft = _config.frenzySeconds;
            _frenzyShriek = frenzyShriekEvery;
            spawner.StartFrenzy(lane, _config.FrenzyStepFactorAt(_level), _config.frenzyStepGap, _config.frenzyOtherCups);
            _orders.Held = true; // Mode B: the wild machine brews the order, and the order stays put
            if (steam != null)
                steam.Erupt(lane, _config.frenzySeconds);
            audioService.Play(GameSfx.MachineFrenzy);
            _haptics.Pattern(HapticPatterns.Pulses(2, audioConfig.missHapticMs, 60));
            neonFlash.Blink(4, 0.18f);
            hud.SetCountdown(Txt.TerribleTen, Mathf.CeilToInt(_frenzyLeft));
            Say(Quip.FrenzyStart);
        }

        /// <summary>A machine whose lane is open (a broken stool closes its upper lane).</summary>
        int PickFrenzyLane()
        {
            int start = _eventRng.NextInt(0, LanePositionExtensions.Count);
            for (int i = 0; i < LanePositionExtensions.Count; i++)
            {
                int lane = (start + i) % LanePositionExtensions.Count;
                if (!_ladders.LaneClosed(lane))
                    return lane;
            }

            return -1;
        }

        void UpdateFrenzy(float dt)
        {
            _frenzyLeft -= dt;
            _frenzyShriek -= dt;
            if (_frenzyShriek <= 0f && _frenzyLeft > 1f)
            {
                _frenzyShriek = frenzyShriekEvery;
                audioService.Play(GameSfx.MachineFrenzy);
            }

            hud.SetCountdown(Txt.TerribleTen, Mathf.Max(0, Mathf.CeilToInt(_frenzyLeft)));
            if (_frenzyLeft <= 0f)
                EndFrenzy();
        }

        void EndFrenzy()
        {
            if (!_frenzy)
                return;

            Say(Quip.FrenzyEnd); // quiet after the shift: Say only talks in live play
            if (State is GameState.Playing or GameState.Breather)
                Grant(Award.TerribleTen); // lived through it
            _frenzy = false;
            spawner.StopFrenzy();
            _orders.Held = false;
            if (steam != null)
                steam.Stop();
            hud.SetCountdown(Txt.TerribleTen, -1);
            _events.FrenzyEnded(_level);
        }

        /// <summary>From level 5 on, now and then a few calmer points: slower cups, one fewer on screen.</summary>
        void UpdateQuietSpell()
        {
            switch (_quiet.Tick(_score.TotalScore, _level, _rush || _frenzy || _blackout))
            {
                case QuietChange.Started:
                    _tempo.StepFactor = _config.quietStepFactor;
                    spawner.ExtraCups = _config.quietExtraCups;
                    hud.FlashBanner(Loc.T(Txt.QuietSpell), levelBannerSeconds);
                    Say(Quip.QuietStart);
                    break;
                case QuietChange.Ended:
                    _tempo.StepFactor = 1f;
                    spawner.ExtraCups = 0;
                    hud.FlashBanner(Loc.T(Txt.FullSpeed), levelBannerSeconds);
                    audioService.Play(GameSfx.LevelUp);
                    Say(Quip.QuietEnd);
                    break;
            }
        }

        void StartEvent(ShiftEvent shiftEvent)
        {
            if (shiftEvent == ShiftEvent.None)
                return;

            if (shiftEvent == ShiftEvent.RushHour)
            {
                StartRush();
                return;
            }

            if (shiftEvent == ShiftEvent.MachineFrenzy)
            {
                StartFrenzy();
                return;
            }

            if (shiftEvent == ShiftEvent.Blackout)
            {
                StartBlackout();
                return;
            }

            int side = LadderService.PickSide(shiftEvent, BaristaUpSide(), _eventRng);
            if (_ladders.State(side) != LadderState.Standing)
                return;

            // The ladder mishaps are Noir's doing: he walks up to the stool first, and the mishap
            // lands with his shove (OnNoirBumped). Paprika just jumps up.
            if (shiftEvent != ShiftEvent.CatOnLadder && blackCat != null)
            {
                _pendingBump = shiftEvent;
                _pendingSide = side;
                blackCat.Visit(laneConfig.GetBaristaSlot(LadderService.UpperLane(side)).x, Outward(side));
                return;
            }

            ApplyLadderEvent(shiftEvent, side);
        }

        /// <summary>
        /// Noir's shove: a shake if Miro is up on that stool now (it only ever shakes under him),
        /// otherwise the planned mishap (a shake aimed at him that finds the stool empty knocks it askew).
        /// </summary>
        /// <summary>
        /// Noir has reached the stool: what he does depends on where Miro stands now - the tail
        /// for a stool with Miro on it (it shakes), his hind legs to push one over, a shoulder
        /// to knock one askew.
        /// </summary>
        NoirShove OnNoirArrived()
        {
            if (_pendingBump == ShiftEvent.None)
                return NoirShove.Shoulder;

            _pendingBump = LadderService.BumpOutcome(_pendingBump, _pendingSide, BaristaUpSide());
            return _pendingBump switch
            {
                ShiftEvent.LadderCreak => NoirShove.Tail,
                ShiftEvent.LadderRepair => NoirShove.Rear,
                _ => NoirShove.Shoulder
            };
        }

        /// <summary>The blow lands: the mishap decided on arrival happens now.</summary>
        void OnNoirBumped()
        {
            if (_pendingBump == ShiftEvent.None)
                return;

            ShiftEvent mishap = _pendingBump;
            _pendingBump = ShiftEvent.None;
            ApplyLadderEvent(mishap, _pendingSide);
        }

        void ApplyLadderEvent(ShiftEvent shiftEvent, int side)
        {
            if (!_ladders.StartOn(side, shiftEvent))
                return;

            audioService.Play(shiftEvent switch
            {
                ShiftEvent.CatOnLadder => GameSfx.CatMeow,
                ShiftEvent.LadderCreak => GameSfx.LadderCreak,
                ShiftEvent.LadderRepair => GameSfx.LadderBreak,
                _ => GameSfx.LadderKnock
            });
            Say(shiftEvent switch
            {
                ShiftEvent.CatOnLadder => Quip.CatOnLadder,
                ShiftEvent.LadderCreak => Quip.LadderCreak,
                ShiftEvent.LadderSlowClimb => Quip.LadderSlowClimb,
                _ => Quip.LadderToppled
            });

            // A climb already headed to a stool that is now blocked has nowhere to arrive.
            if (_climbTarget.HasValue && LadderService.SideOf(_climbTarget.Value) == side && _ladders.Blocks(side))
            {
                _climbTarget = null;
                barista.MoveTo(barista.Current);
            }

            RenderLadder(side);
        }

        /// <summary>A creaking ladder gave way: Miro drops to the counter below and the cup on his tray breaks.</summary>
        void LadderBrokeUnderBarista(int side)
        {
            audioService.Play(GameSfx.LadderBreak);
            if (BaristaUpSide() != side)
                return;

            barista.Fall(LadderService.LowerLane(side), Outward(side));
            Say(Quip.LadderBroke);
            _score.RegisterMiss();
            ShowBrokenCup(new Vector2(barista.transform.localPosition.x, laneConfig.barLineY));
            _haptics.OneShot(audioConfig.missHapticMs);
            cat.Play();
            _penalty.AddStain();
            Shake(_penalty.Stains >= _penalty.MaxStains ? 2f : 1f);
        }

        void StartRush()
        {
            _rush = true;
            _rushLeft = _config.rushHourSeconds;
            _tempo.StepFactor = _config.rushStepFactor;
            spawner.ExtraCups = _config.rushExtraCups;
            audioService.Play(GameSfx.RushBell);
            audioService.SetRushHour(true);
            neonFlash.Blink(3, 0.25f);
            hud.SetRushCountdown(Mathf.CeilToInt(_rushLeft));
            Say(Quip.RushStart);
        }

        void EndRush()
        {
            if (!_rush)
                return;

            Say(Quip.RushEnd); // quiet after the shift: Say only talks in live play

            _rush = false;
            _tempo.StepFactor = 1f;
            spawner.ExtraCups = 0;
            audioService.SetRushHour(false);
            hud.SetRushCountdown(-1);
            _events.RushEnded(_level);
        }

        void OnScoreChanged(int _)
        {
            if (State == GameState.Title || _level <= 0)
                return;

            int level = _config.Events.LevelFor(_score.TotalScore);
            if (level <= _level)
                return;

            _level = level;
            hud.SetLevel(level);
            hud.FlashBanner(Loc.F(Txt.LevelBanner, level), levelBannerSeconds);
            audioService.Play(GameSfx.LevelUp);
            neonFlash.Flash(); // 1.2.0: the bar neon marks a new level too
            SetNight(level);
            if (level >= 5)
                Grant(Award.Level5);
        }

        /// <summary>What follows the level outside the event director: the night on the glass, golden cups.</summary>
        void SetNight(int level)
        {
            if (windowLife != null)
                windowLife.SetLevel(level);
            bool golden = _config != null && !IsDemo && !_tutorial && level >= _config.goldenFromLevel;
            spawner.GoldenChance = golden ? _config.goldenChance : 0f;
            spawner.GoldenStepFactor = golden ? _config.goldenStepFactor : 1f;
        }

        void RenderLadder(int side)
        {
            if (side < ladderViews.Length && ladderViews[side] != null)
                ladderViews[side].Show(_ladders.State(side), _ladders.RepairsLeft(side), _config.ladderRepairPresses);
        }

        /// <summary>Everything back to a quiet café: no rush, ladders up, no climb.</summary>
        void ResetShiftEvents()
        {
            EndRush();
            EndFrenzy();
            EndBlackout();
            _tips?.Reset();
            if (tipCoin != null)
                tipCoin.enabled = false;
            if (steam != null)
                steam.Clear();
            _events.Reset();
            _ladders.Reset();
            _quiet.Reset();
            _quips.Reset();
            _pendingBump = ShiftEvent.None;
            if (blackCat != null)
                blackCat.Hide();
            _tempo.StepFactor = 1f;
            spawner.ExtraCups = 0;
            if (bubble != null)
                bubble.Hide();
            _climbTarget = null;
            foreach (LadderView view in ladderViews)
            {
                if (view != null)
                    view.ResetAll();
            }

            hud.ClearBanner();
        }

        /// <summary>
        /// Maps a touch onto the device: the MENU pill, a lane cap, or nothing. Keyboard presses
        /// already know their lane (or that they are the back button).
        /// </summary>
        Press ResolveDeviceButton(Press press, out bool menuButton)
        {
            menuButton = press.Menu;
            if (!press.HasScreenPosition || pointer == null)
                return press;

            Ray ray = pointer.ScreenRay(press.ScreenPosition);
            if (deviceShell.MenuHit(ray))
            {
                deviceShell.PressMenu();
                menuButton = true;
                return press;
            }

            return deviceShell.TryCapHit(ray, out LanePosition lane) ? press.WithLane(lane) : press;
        }

        bool LeverPressed(in Press press) =>
            press.HasScreenPosition && pointer != null && deviceShell.LeverHit(pointer.ScreenRay(press.ScreenPosition));

        // ------------------------------------------------------------------ menu

        /// <summary>
        /// Opens the MENU card and freezes the game under it: every system runs on scaled time,
        /// so a zero time scale holds the cups, the flow's timers and the animations exactly
        /// where they were. The attract demo is not a shift to pause; it hands back the title.
        /// </summary>
        void OpenMenu()
        {
            if (_flow.IsDemo)
                EnterTitle();

            _menuPausedRound = State is GameState.Playing or GameState.Breather;
            Time.timeScale = 0f;
            menu.Open(_menuPausedRound, _settings, _mode, OnlineScores.Backend.Available);
            audioService.Play(GameSfx.LeverClick);
        }

        void CloseMenu()
        {
            menu.Close();
            Time.timeScale = 1f;
            _menuPausedRound = false;
            if (State == GameState.Title)
                _flow.EnteredTitle(Time.time); // the attract delay starts over
        }

        void HandleMenuTap(in Press press)
        {
            if (!press.HasScreenPosition || pointer == null || !pointer.TryLcdPoint(press.ScreenPosition, out Vector3 lcdPoint))
                return;

            MenuAction action = menu.Hit(lcdPoint);
            if (action == MenuAction.None)
                return;

            audioService.Play(GameSfx.LeverClick);
            switch (action)
            {
                case MenuAction.Resume:
                    CloseMenu();
                    break;
                case MenuAction.ToggleMusic:
                    _settings.ToggleMusic();
                    break;
                case MenuAction.ToggleSound:
                    _settings.ToggleSfx();
                    break;
                case MenuAction.FlipMode:
                    SwitchModeFromMenu();
                    break;
                case MenuAction.OnlineScores:
                    ShowOnlineScores();
                    return;
                case MenuAction.ToggleLanguage:
                    _settings.ToggleLanguage();
                    break;
                case MenuAction.ShowScores:
                    menu.ShowScores(_mode, _profile.TopScores(_mode), StatsText());
                    return;
                case MenuAction.Back:
                    menu.ShowMain();
                    break;
                case MenuAction.NextCupSet:
                    _profile.SelectNextCupSet(); // OnProfileChanged dresses the cups
                    if (!menu.ShowingScores)
                        break; // the row on the main page
                    ShowMissionsPage();
                    return;
                case MenuAction.EndShift:
                    CloseMenu();
                    Apply(_flow.PenaltyGameOver());
                    return;
                case MenuAction.Quit:
                    Quit();
                    return;
            }

            if (menu.IsOpen)
                menu.Render(_settings, _mode);
            titleToggles.Render();
        }

        /// <summary>
        /// A shift belongs to one mode, so switching mid-shift ends it: the score so far still
        /// goes on the list, and the menu stays open over the title in the new mode.
        /// </summary>
        void SwitchModeFromMenu()
        {
            if (_menuPausedRound)
            {
                _profile.SubmitScore(_mode, _score.TotalScore, System.DateTime.Now, out _);
                OnlineScores.Backend.Submit(_mode, _score.TotalScore);
            }

            FlipMode();
            if (State != GameState.Title)
                EnterTitle();

            menu.Open(false, _settings, _mode, OnlineScores.Backend.Available);
            _menuPausedRound = false;
        }

        /// <summary>
        /// Google's leaderboard for the current mode; a player who is not signed in is asked first
        /// (the sign-in sheet and the board both open over the paused game).
        /// </summary>
        void ShowOnlineScores(bool all = false)
        {
            IOnlineScores online = OnlineScores.Backend;
            if (!online.Available)
                return;

            GameMode mode = _mode;
            void Show()
            {
                if (all)
                    online.ShowAllBoards(); // the title card: A, B and the daily challenge
                else
                    online.ShowBoard(mode);
            }

            if (online.SignedIn)
            {
                Show();
                return;
            }

            online.SignIn(ok =>
            {
                if (!ok)
                    return;

                Show();
                SyncCloudProfile();
            });
        }

        // ------------------------------------------------------------------ daily challenge, stats (1.2.0)

        bool _daily;
        int _shiftCatches;
        int _shiftBestStreak;

        /// <summary>The first daily attempt of the day is scored and sent; later ones are practice.</summary>
        string DailyResult(int total)
        {
            if (!_daily)
                return null;

            string today = DailyChallenge.Today;
            if (_profile.TryRecordDaily(today, total))
            {
                OnlineScores.Backend.SubmitDaily(total);
                return Loc.T(Txt.DailyScored);
            }

            return Loc.F(Txt.DailyPractice, _profile.DailyScore(today));
        }

        /// <summary>
        /// 1.3.0: the shift counts towards today's three missions. Returns the line for the
        /// receipt: new cups first, else a finished mission, else null.
        /// </summary>
        string MissionResult(int total)
        {
            string today = DailyChallenge.Today;
            int finished = _profile.AdvanceMissions(today, Tally(total), NightPhases.IsWinter(System.DateTime.Now), _newCupSets);
            if (_profile.DayStreak(today) >= Awards.RegularDays)
                Grant(Award.Regular);
            if (_profile.AllCupSetsUnlocked)
                Grant(Award.FullCupboard);

            if (_newCupSets.Count > 0)
                return Loc.F(Txt.CupsUnlocked, CupSetName(_newCupSets[0]));
            return finished > 0 ? Loc.T(Txt.MissionDoneNote) : null;
        }

        ShiftTally Tally(int total) => new()
        {
            cups = _shiftCatches, streak = _shiftBestStreak, score = total, tips = _shiftTips,
            golden = _shiftGolden, shooed = _shiftShooed, repaired = _shiftRepaired, level = _level,
            blackouts = _shiftBlackouts, daily = _daily
        };

        Mission[] _missions;
        string _missionDay;
        readonly bool[] _missionSaid = new bool[DailyMissions.PerDay];

        /// <summary>A banner the moment the shift so far finishes one of today's missions (it is counted at the end).</summary>
        void UpdateMissions()
        {
            if (IsDemo || _missions == null)
                return;

            ShiftTally shift = Tally(_score.TotalScore);
            for (int i = 0; i < _missions.Length; i++)
            {
                if (_missionSaid[i] || _missions[i].Kind == MissionKind.Daily) // that one is done by starting
                    continue;

                int before = _profile.MissionProgress(_missionDay, i);
                if (before >= _missions[i].Target || DailyMissions.Advance(_missions[i], before, shift) < _missions[i].Target)
                    continue;

                _missionSaid[i] = true;
                hud.FlashBanner(Loc.T(Txt.MissionDoneNote), 2.5f);
                audioService.Play(GameSfx.ComboBonus);
            }
        }

        static string CupSetName(string id)
        {
            int index = CupSetCatalog.IndexOf(id);
            return Loc.CupSet(index, index >= 0 ? CupSetCatalog.All[index].Name : id);
        }

        int MissionsFinishedToday()
        {
            string today = DailyChallenge.Today;
            Mission[] missions = DailyMissions.For(today);
            int done = 0;
            for (int i = 0; i < missions.Length; i++)
            {
                if (_profile.MissionProgress(today, i) >= missions[i].Target)
                    done++;
            }

            return done;
        }

        void RenderMissionsCard() =>
            titleToggles.SetMissions(MissionsFinishedToday(), _profile.DayStreak(DailyChallenge.Today));

        /// <summary>The missions page of the menu: today's three, the streak, the next cups and the cup-set row.</summary>
        void ShowMissionsPage()
        {
            string today = DailyChallenge.Today;
            Mission[] missions = DailyMissions.For(today);
            var text = new System.Text.StringBuilder();
            for (int i = 0; i < missions.Length; i++)
            {
                int progress = _profile.MissionProgress(today, i);
                text.Append(Loc.Mission((int)missions[i].Kind, missions[i].Target)).Append('\n').Append("<size=85%>")
                    .Append(progress >= missions[i].Target ? Loc.T(Txt.MissionDone) : $"{progress}/{missions[i].Target}")
                    .Append("</size>\n<size=40%>\n</size>");
            }

            text.Append("<size=75%>").Append(Loc.F(Txt.MissionsFooter, _profile.DayStreak(today), _profile.MissionsDone));
            foreach (CupSet set in CupSetCatalog.All)
            {
                if (set.Missions > 0 && !_profile.IsCupSetUnlocked(set.Id))
                {
                    text.Append('\n').Append(Loc.F(Txt.NextCups, CupSetName(set.Id), set.Missions));
                    break;
                }
            }
            if (NightPhases.IsWinter(System.DateTime.Now) && !_profile.IsCupSetUnlocked(CupSetCatalog.WinterId))
                text.Append('\n').Append(Loc.T(Txt.WinterCupsHint));
            text.Append("</size>");

            menu.ShowMissions(text.ToString(), Loc.F(Txt.CupsRow, CupSetName(_profile.SelectedCupSet)));
        }

        string StatsText() => Loc.F(Txt.StatsLine,
            _profile.ShiftsPlayed, _profile.CupsCaught, _profile.LongestStreak, _profile.HighestLevel);

        /// <summary>The first skin still locked and what earns it ("ASH 250 A"); null when all are in.</summary>
        string NextSkinHint()
        {
            for (int i = 0; i < SkinCatalog.All.Count; i++)
            {
                Skin skin = SkinCatalog.All[i];
                if (SkinCatalog.IsDefault(skin.Id) || _profile.IsUnlocked(skin.Id))
                    continue;

                string name = Loc.Skin(i, skin.Name);
                if (skin.Id == SkinCatalog.NeonId)
                    return $"{name} 1000";
                for (int m = 0; m < modeConfigs.Length; m++)
                {
                    if (modeConfigs[m].unlockSkinId == skin.Id)
                        return $"{name} {modeConfigs[m].unlockSkinScore} {((GameMode)m).Letter()}";
                }
            }

            return null;
        }

        static void Quit()
        {
            Time.timeScale = 1f;
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        /// <summary>Android sends the app to the background mid-shift: come back to a paused game, not to three stains.</summary>
        void OnApplicationPause(bool paused)
        {
            if (paused)
                PauseForInterruption();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused)
                PauseForInterruption();
        }

        void PauseForInterruption()
        {
            if (_flow == null || menu == null || menu.IsOpen || _flow.IsDemo)
                return;

            if (State is GameState.Playing or GameState.Breather)
                OpenMenu();
        }

        /// <summary>Toggles and the lever take the tap before it can start a round.</summary>
        bool TitleScreenConsumed(in Press press)
        {
            if (!press.HasScreenPosition || pointer == null)
                return false;

            // On the glass: the tap becomes a point in the LCD scene for the toggles and the clock.
            if (pointer.TryLcdPoint(press.ScreenPosition, out Vector3 lcdPoint))
            {
                switch (titleToggles.TryHandleTap(lcdPoint))
                {
                    case TitleTap.Online:
                        ShowOnlineScores(all: true);
                        return true;
                    case TitleTap.Daily:
                        if (_mode != GameMode.A)
                            FlipMode(); // the challenge plays by mode A's rules
                        _daily = true;
                        return false; // the tap starts the shift like any other
                    case TitleTap.Awards:
                        ShowAwards();
                        return true;
                    case TitleTap.Missions:
                        OpenMenu();
                        ShowMissionsPage();
                        return true;
                    case TitleTap.Toggle:
                        return true;
                }

                if (clock != null && clock.TryHandleTap(lcdPoint))
                    return true;
            }

            // On the body: the lever is real geometry, so it is hit-tested in 3D.
            if (deviceShell.LeverHit(pointer.ScreenRay(press.ScreenPosition)))
            {
                FlipMode();
                return true;
            }

            return false;
        }

        // ------------------------------------------------------------------ states

        void EnterTitle()
        {
            _daily = false;
            titleToggles.SetDaily(_profile.DailyDone(DailyChallenge.Today), _profile.DailyScore(DailyChallenge.Today));
            titleToggles.SetSkinHint(NextSkinHint());
            RenderMissionsCard();
            LeaveDemo();
            SetNight(1);
            _flow.EnteredTitle(Time.time);
            spawner.SpawningEnabled = false;
            spawner.DespawnAll();
            ResetRoundState();
            PresentTitleBarista();
            hud.ShowTitle();
            titleToggles.Render();
            audioService.StartMusic();
        }

        /// <summary>
        /// The LCD look hides Miro so the clock and title stay readable; the painted diorama
        /// keeps him on, wiping the counter off to the side (ScreenStyle.titleBaristaWipes).
        /// </summary>
        void PresentTitleBarista()
        {
            ScreenStyle style = EffectiveStyle;
            bool wipes = style != null && style.titleBaristaWipes;
            if (wipes)
                barista.WipeAt(style.titleBaristaPosition, style.titleBaristaFacesLeft, style.titleWipePeriod);
            barista.SetVisible(wipes);
        }

        /// <summary>The pilot plays a real round with the effects and haptics muted; any press takes over.</summary>
        void EnterDemo()
        {
            audioService.SfxMuted = true;
            _haptics.Muted = true;
            _pilot.Reset();
            _flow.EnteredDemo(Time.time);

            BeginRound();
            hud.ShowDemo();
        }

        void LeaveDemo()
        {
            audioService.SfxMuted = false;
            _haptics.Muted = false;
        }

        /// <summary>
        /// The press that starts the shift is also the first move (OnPressed applies it once
        /// the flow accepts lane moves): tapping the bottom-right quadrant to begin and finding
        /// the barista top-left would cost the first cup.
        /// </summary>
        void StartRound()
        {
            LeaveDemo();
            _flow.RoundStarted();
            BeginRound();
            hud.ShowPlaying();
        }

        void BeginRound()
        {
            // The daily challenge: the same cups and café events for everyone today.
            int? seed = _daily ? DailyChallenge.Seed(DailyChallenge.Today) : null;
            _spawnRng.Reseed(seed);
            _eventRng.Reseed(seed * 31 + 7);
            _shiftCatches = 0;
            _shiftBestStreak = 0;
            _shiftTips = 0;
            _shiftGolden = 0;
            _shiftShooed = 0;
            _shiftRepaired = 0;
            _shiftBlackouts = 0;
            _missionDay = DailyChallenge.Today;
            _missions = DailyMissions.For(_missionDay);
            System.Array.Clear(_missionSaid, 0, _missionSaid.Length);

            ResetRoundState();
            _level = 1;
            SetNight(1);
            hud.SetLevel(1);
            barista.SetVisible(true);
            RenderOrderPanel(); // the flow is already Playing here; ResetRoundState could not show it before
            spawner.BeginRound();

            if (_daily)
                hud.FlashBanner(Loc.T(Txt.DailyBanner), 3f);

            _tutorial = !IsDemo && !_profile.TutorialDone;
            _tutorialCatches = 0;
            _tutorialMissSaid = false;
            if (_tutorial)
                TutorialSay(Txt.TutorialButtons);
        }

        // ------------------------------------------------------------------ first-shift tutorial (1.2.0)

        const int TutorialCatches = 6;
        bool _tutorial;
        int _tutorialCatches;
        bool _tutorialMissSaid;

        void TutorialSay(Txt line)
        {
            if (bubble != null)
                bubble.Say(Loc.T(line), hintBubbleSeconds);
        }

        /// <summary>The cap for the cup nearest its catch point glows until Miro stands there.</summary>
        void UpdateTutorial()
        {
            CupController next = null;
            foreach (CupController cup in spawner.ActiveCups)
            {
                if (next == null || cup.StepIndex > next.StepIndex)
                    next = cup;
            }

            LanePosition? lane = next != null ? (LanePosition)next.Lane : null;
            deviceShell.Hint(lane.HasValue && barista.Current != lane.Value ? lane : null);
        }

        void TutorialCaught()
        {
            if (!_tutorial)
                return;

            _tutorialCatches++;
            if (_tutorialCatches == 1)
                TutorialSay(Txt.TutorialCatch);
            else if (_tutorialCatches >= TutorialCatches)
                EndTutorial();
        }

        void TutorialMissed()
        {
            if (!_tutorial || _tutorialMissSaid)
                return;

            _tutorialMissSaid = true;
            TutorialSay(Txt.TutorialStains);
        }

        void EndTutorial()
        {
            _tutorial = false;
            deviceShell.Hint(null);
            _profile.MarkTutorialDone();
        }

        void ResetRoundState()
        {
            _rolledOver = false;
            _tutorial = false;
            deviceShell.Hint(null);
            ResetShiftEvents();
            _level = 0;
            hud.SetLevel(0);
            _tempo.Reset();
            _score.Reset();
            _penalty.Reset();
            _orders.Reset();
            barista.ResetToDefault();
            deviceShell.ResetAll();
            stainStrip.ResetAll();
            cat.Stop();
            neonFlash.Clear();
            if (neonCat != null)
                neonCat.Stop();
            screenDim.Clear();
            hud.SetScore(_score.DisplayScore);
            RenderOrderPanel();

            foreach (TimedSpriteFx fx in brokenCupFx)
                fx.Hide();
        }

        void OnGameOverTriggered()
        {
            Apply(_flow.PenaltyGameOver());
        }

        void EnterGameOver()
        {
            _flow.EnteredGameOver(Time.time);
            if (_tutorial)
                EndTutorial();
            ResetShiftEvents();
            spawner.SpawningEnabled = false;
            spawner.DespawnAll();
            barista.SetVisible(false); // the result text sits where the barista stands
            orderPanel.Hide();

            int total = _score.TotalScore;
            bool newRecord = _profile.SubmitScore(_mode, total, System.DateTime.Now, out int rank);
            OnlineScores.Backend.Submit(_mode, total); // Play Games; dropped quietly when offline or signed out
            string unlockedName = UnlockSkins(total);
            string note = null;
            bool share = false;
            if (!IsDemo)
            {
                _profile.RecordShift(_shiftCatches, _shiftBestStreak, _level, _shiftTips, _shiftGolden);
                string daily = DailyResult(total);
                string mission = MissionResult(total);
                note = _newCupSets.Count > 0 ? mission : daily ?? mission; // new cups are rarer than a daily score
                share = _daily;
                _shareScore = _profile.DailyScore(DailyChallenge.Today);
            }
            Grant(Award.FirstShift);
            Awards.ForScore(total, _mode == GameMode.B, _awardScratch);
            foreach (Award award in _awardScratch)
                Grant(award);

            hud.SetBest(_profile.Best(_mode));
            hud.ShowGameOver(_score.DisplayScore, _profile.Best(_mode), newRecord, unlockedName, rank, note, share);

            // Play's review card, at a good moment: a shift that matched or beat the player's best.
            if (!IsDemo && total > 0 && total >= _profile.Best(_mode) && _profile.ReviewDue(Application.version))
            {
                _profile.MarkReviewAsked(Application.version);
                AndroidSheets.AskForReview();
            }

            // Lights down for the night; in the painted diorama Sablé curls up on the counter.
            ScreenStyle style = EffectiveStyle;
            float dim = style != null && style.gameOverDim > 0f ? style.gameOverDim : gameOverDimAlpha;
            screenDim.Hold(dim);
            if (style != null && style.catAsleepA != null)
                cat.Sleep(style.catAsleepA, style.catAsleepB, style.catAsleepX);
            audioService.Play(GameSfx.GameOver);
            _haptics.Pattern(HapticPatterns.Pulses(
                audioConfig.gameOverHapticPulses,
                audioConfig.gameOverHapticMs,
                audioConfig.gameOverHapticGapMs));
        }

        /// <summary>Returns the name of a skin earned this round, or null.</summary>
        string UnlockSkins(int totalScore)
        {
            SkinCatalog.UnlockedBy(_config.unlockSkinId, _config.unlockSkinScore, totalScore, _rolledOver, _unlocks);

            string first = null;
            foreach (string id in _unlocks)
            {
                if (_profile.Unlock(id) && first == null && SkinCatalog.TryGet(id, out Skin skin))
                    first = Loc.Skin(SkinCatalog.IndexOf(id), skin.Name);
            }

            return first;
        }

        // ------------------------------------------------------------------ cups

        /// <summary>Mode B cups are coloured on launch; Mode A leaves the prefab tint alone.</summary>
        void PaintCup(CupController cup)
        {
            if (!_orders.Enabled)
                return;

            // Mode B: the wild machine brews nothing but the order (the terrible ten seconds).
            int colour = _frenzy && cup.Lane == spawner.FrenzyLane ? _orders.CurrentOrder : _orders.RollCupColour();
            cup.Paint(colour, _config.orderColors[colour]);
        }

        /// <summary>
        /// A cup reached K5: the barista's lane at that moment decides the outcome (GDD 2.2),
        /// and in Mode B its colour decides whether it should have been caught at all (GDD 3).
        /// </summary>
        void ResolveCup(CupController cup)
        {
            bool present = (int)barista.Current == cup.Lane && !_climbTarget.HasValue; // mid-climb he is in no slot
            bool golden = cup.Golden;
            if (golden && !present)
            {
                // A golden cup nobody caught only breaks: no stain, and the streak lives on.
                cup.Drop(laneConfig.barLineY, cupFallGravity, cupFallCarry, cupFallSpin);
                return;
            }

            CatchOutcome outcome = CatchRules.Resolve(present, golden || _orders.IsWanted(cup.Colour));

            if (outcome == CatchOutcome.Caught)
            {
                spawner.ReturnCup(cup);
                int before = _score.TotalScore;
                _bonusJustNow = golden;
                _score.RegisterCatch(golden ? _config.goldenWorth : 1);
                if (golden)
                    CaughtGolden();
                PopCatch(_score.TotalScore - before);
                TutorialCaught();
                _shiftCatches++;
                _shiftBestStreak = Mathf.Max(_shiftBestStreak, _score.Combo);
                if (_score.Combo == 25) Grant(Award.Streak25);
                if (_score.Combo == 50) Grant(Award.Streak50);
                _tempo.RegisterCatch();
                _orders.RegisterCorrectCatch();
                if (golden)
                    barista.ShowCheerPose(EventPoseSeconds);
                else
                    barista.ShowCatchPose(_config.catchPoseDuration);
                audioService.Play(GameSfx.Catch);
                _haptics.OneShot(audioConfig.catchHapticMs);
                return;
            }

            if (!CatchRules.IsPenalised(outcome))
            {
                spawner.ReturnCup(cup); // an unwanted colour was correctly let through
                return;
            }

            // Missed or WrongCatch: the cup ends up on the floor either way. The combo breaks
            // now; the crash, the stain and the cat wait until it actually hits the floor.
            _score.RegisterMiss();
            barista.ShowMissPose(_config.missPoseDuration);
            cup.Drop(laneConfig.barLineY, cupFallGravity, cupFallCarry, cupFallSpin);
        }

        /// <summary>1.3.0: gold on the tray - and with one stain to go, Sablé wipes one off.</summary>
        void CaughtGolden()
        {
            _shiftGolden++;
            Grant(Award.GoldenCup);
            audioService.Play(GameSfx.ComboBonus);
            neonFlash.Flash();
            Say(Quip.GoldenCup);
            if (_penalty.Stains == _penalty.MaxStains - 1 && _penalty.TryRemoveStain())
                cat.Play(force: true);
        }

        /// <summary>1.2.0: "+1" over the tray, with the streak once it reaches 10 ("+1  x12").</summary>
        void PopCatch(int gained)
        {
            Bounds b = barista.Bounds;
            int combo = _score.Combo;
            string text = combo >= 10 ? $"+{gained}  x{combo}" : $"+{gained}";
            hud.Pop(new Vector3(b.center.x, b.max.y + 0.25f, b.center.z), text, _bonusJustNow);
        }

        /// <summary>A small knock of the LCD camera (crash = 1, last stain = stronger); off with haptics.</summary>
        void Shake(float strength)
        {
            if (IsDemo || !_settings.HapticsEnabled || pointer == null || pointer.LcdCamera == null)
                return;

            Transform cam = pointer.LcdCamera.transform;
            if (_shakeLeft <= 0f)
                _cameraHome = cam.localPosition;
            _shakeStrength = Mathf.Max(_shakeLeft > 0f ? _shakeStrength : 0f, strength);
            _shakeLeft = ShakeSeconds;
        }

        void LateUpdate()
        {
            if (_shakeLeft <= 0f || pointer == null || pointer.LcdCamera == null)
                return;

            _shakeLeft -= Time.unscaledDeltaTime;
            Transform cam = pointer.LcdCamera.transform;
            if (_shakeLeft <= 0f)
            {
                cam.localPosition = _cameraHome;
                return;
            }

            Vector2 jitter = Random.insideUnitCircle * (ShakeAmplitude * _shakeStrength * (_shakeLeft / ShakeSeconds));
            cam.localPosition = _cameraHome + new Vector3(jitter.x, jitter.y, 0f);
        }

        /// <summary>A dropped cup reached the floor: it breaks where it landed (review 2026-09-26).</summary>
        void BreakCup(CupController cup)
        {
            Vector2 landing = cup.transform.localPosition;
            bool golden = cup.Golden;
            spawner.ReturnCup(cup);

            ShowBrokenCup(landing);
            if (golden)
            {
                audioService.Play(GameSfx.Miss);
                cat.Play(); // Sablé still has shards to mop, but nobody is blamed
                return;
            }

            TutorialMissed();
            audioService.Play(GameSfx.Miss);
            _haptics.OneShot(audioConfig.missHapticMs);
            cat.Play();
            _penalty.AddStain();
            Shake(_penalty.Stains >= _penalty.MaxStains ? 2f : 1f);
        }

        /// <summary>
        /// The shards stay on the floor until Sablé's mop reaches them (review 2026-09-26: they
        /// used to vanish on their own). With every slot taken the oldest pile is reused.
        /// </summary>
        void ShowBrokenCup(Vector2 position)
        {
            foreach (TimedSpriteFx fx in brokenCupFx)
            {
                if (fx.IsBusy)
                    continue;

                fx.Show(position);
                return;
            }

            if (brokenCupFx.Length > 0)
                brokenCupFx[0].Show(position);
        }

        /// <summary>
        /// The cat walks left to right; a pile vanishes as the mop passes it. A cup that broke
        /// behind a crossing already under way waits for the next one, which starts on its own.
        /// </summary>
        void SweepBrokenCups()
        {
            // Only what the mop passed since the last frame: a pile that lands just behind it stays.
            float mop = cat.IsBusy ? cat.MopX : float.NegativeInfinity;
            float from = mop >= _lastMopX ? _lastMopX : float.NegativeInfinity; // a new crossing restarts on the left
            _lastMopX = mop;

            bool anyLeft = false;
            foreach (TimedSpriteFx fx in brokenCupFx)
            {
                if (!fx.IsBusy)
                    continue;

                float x = fx.Position.x;
                if (cat.IsBusy && x > from && x <= mop)
                    fx.Hide();
                else
                    anyLeft = true;
            }

            if (anyLeft && !cat.IsBusy)
                cat.Play();
        }

        // ------------------------------------------------------------------ events

        void OnOrderChanged(int colour)
        {
            RenderOrderPanel();
        }

        void RenderOrderPanel()
        {
            if (!_orders.Enabled || State == GameState.Title || State == GameState.GameOver)
            {
                orderPanel.Hide();
                return;
            }

            int colour = _orders.CurrentOrder;
            string name = Loc.Order(colour, colour < _config.orderNames.Length ? _config.orderNames[colour] : "");
            orderPanel.Show(colour, _config.orderColors[colour], name);
        }

        void OnCatCrossingStarted()
        {
            if (_catCue.ShouldMeow())
                audioService.Play(GameSfx.CatMeow);
        }

        void OnComboBonusAwarded()
        {
            _bonusJustNow = true;
            audioService.Play(GameSfx.ComboBonus);
            neonFlash.Flash();
        }

        void OnRolloverOccurred()
        {
            _rolledOver = true;
            audioService.Play(GameSfx.ComboBonus);
            neonFlash.Flash();
            if (neonCat != null)
                neonCat.Play(_config.rolloverAnimationSeconds); // GDD 2.7: the city neons form the cat
        }

        void OnMercyTriggered()
        {
            if (_penalty.TryRemoveStain())
                cat.Play(force: true);
        }

        void OnBreatherTriggered()
        {
            if (!_flow.TryStartBreather(Time.time, _config.breatherDuration))
                return;

            spawner.SpawningEnabled = false;
            neonFlash.Blink(_config.breatherNeonBlinks, _config.breatherDuration / Mathf.Max(1, _config.breatherNeonBlinks));
            barista.ShowBreather(_config.breatherDuration, _config.breatherWipePeriod);
        }

        void OnSettingsChanged()
        {
            audioService.ApplySettings();
            ApplyScreenStyle();
            if (Loc.Current != _settings.Language)
                Relocalize();
        }

        /// <summary>English / Polish from the menu: every line on screen is set again.</summary>
        void Relocalize()
        {
            Loc.Set(_settings.Language);
            ApplyCupSet(); // the menu row's words
            hud.Relocalize();
            titleToggles.Render();
            RenderOrderPanel();
            if (menu.IsOpen)
                menu.Render(_settings, _mode);
        }

        void OnProfileChanged()
        {
            OnlineScores.Backend.SaveProfile(_profile.Json); // dropped until the cloud copy was read
            ApplySkin();
            ApplyCupSet();
            RenderMissionsCard();
            hud.SetBest(_profile.Best(_mode)); // a cloud copy can bring a better record (it showed 000 until the next shift)
            titleToggles.SetDaily(_profile.DailyDone(DailyChallenge.Today), _profile.DailyScore(DailyChallenge.Today));
            titleToggles.SetSkinHint(NextSkinHint());
        }

        void ApplyCupSet()
        {
            CupSkin.Dress(CupSetCatalog.IndexOf(_profile.SelectedCupSet));
            menu.SetCups(Loc.F(Txt.CupsRow, CupSetName(_profile.SelectedCupSet)));
            if (_orders != null)
                RenderOrderPanel();
        }

        void ApplySkin()
        {
            SkinCatalog.TryGet(_profile.SelectedSkin, out Skin skin);
            deviceShell.ApplySkin(skin);
        }
    }
}
