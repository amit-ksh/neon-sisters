using System;
using Godot;
using NeonSisters.Audio;
using NeonSisters.Fx;
using NeonSisters.Gameplay;
using NeonSisters.Gestures;
using NeonSisters.UI;

namespace NeonSisters.Core;

/// <summary>Root of the game: feeds <see cref="GameFlow"/> with input and shows the screen that belongs to its state.</summary>
public partial class GameRoot : Node
{
    /// <summary>--goto=boss starts here: the end of the last rail move, so the Foreman comes in two seconds.</summary>
    private const double BossSecond = 58;

    /// <summary>Tells the launcher that somebody closed the game on purpose.</summary>
    private const int QuitExitCode = 10;

    private readonly GameFlow _flow = new();
    private readonly PalmRaiseDetector _palm = new();
    private readonly ScreenConfirm _confirm = new();
    private readonly AttractShow _show = new();
    private readonly TutorialGuide _guide = new();
    private readonly InitialsEntry _entry = new();
    private readonly HoldToConfirm _letterHold = new(InitialsEntry.HoldSeconds);
    private readonly SessionLog _log = new();
    private readonly SessionStore _store = new(Launch.Options.DataDirectory ?? OS.GetUserDataDir());
    private readonly SisterPicker _picker = new();
    private readonly BotProfile? _bot = BotProfile.Named(Launch.Options.Bot ?? (IsBench ? "average" : ""));
    private InputRouter? _router;
    private StaffKeys? _staff;
    private BattleView? _battle;
    private AttractScreen? _attract;
    private TutorialScreen? _tutorial;
    private SelectScreen? _select;
    private SisterStage? _stage;
    private IntroScreen? _intro;
    private Hud? _hud;
    private ResultsScreen? _results;
    private InitialsScreen? _initials;
    private LeaderboardScreen? _leaderboard;
    private LostHandScreen? _lostHand;
    private AudioDirector? _audio;
    private int _cheers;
    private HoldRing? _ring;
    private Control? _crosshair;
    private SisterId _sister;
    private InputSource _lastSource;
    private SessionRecord? _session;
    private bool _isStored;
    private FlowState _shown;
    private bool _wantsReset;
    private bool _wantsSkip;

    public FlowState State => _flow.State;

    // For the state log.
    public TutorialGuide Tutorial => _guide;
    public InitialsEntry Initials => _entry;
    public SessionLog Log => _log;

    private static bool IsBench => Launch.Options.BenchSeconds > 0;
    private static bool IsBossFight => IsBench || string.Equals(Launch.Options.Goto, "boss", StringComparison.OrdinalIgnoreCase);

    /// <summary>Where the ring of a held fist is. Null = round the crosshair.</summary>
    private Vector2? RingPlace => _flow.State switch
    {
        FlowState.Leaderboard => new Vector2(0.9f, 0.5f),
        FlowState.Initials when InitialsEntry.CellAt(_router!.AimNormalized.X, _router.AimNormalized.Y) is var cell and not HoldToConfirm.NoTarget =>
            new Vector2((float)InitialsEntry.CentreOf(cell).X, (float)InitialsEntry.CentreOf(cell).Y),
        _ => HasCrosshair ? null : new Vector2(0.5f, 0.87f)
    };

    private bool HasCrosshair => _flow.State is FlowState.Tutorial or FlowState.Select or FlowState.Play or FlowState.Initials && !IsBotPlaying;

    private bool IsFightOver => _battle!.Battle is { Outcome: not SessionOutcome.Running };

    /// <summary>With --bot nobody has to stand in front of the camera during the fight.</summary>
    private bool IsBotPlaying => _bot != null && _flow.State == FlowState.Play;

    public override void _Ready()
    {
        _router = GetNode<InputRouter>("/root/Router");
        _battle = GetNode<BattleView>("%BattleView");
        _attract = GetNode<AttractScreen>("%Attract");
        _tutorial = GetNode<TutorialScreen>("%Tutorial");
        _tutorial.Open(_guide);
        _select = GetNode<SelectScreen>("%Select");
        _stage = GetNode<SisterStage>("%SisterStage");
        _intro = GetNode<IntroScreen>("%Intro");
        _hud = GetNode<Hud>("%Hud");
        _results = GetNode<ResultsScreen>("%Results");
        _initials = GetNode<InitialsScreen>("%Initials");
        _initials.Open(_entry);
        _leaderboard = GetNode<LeaderboardScreen>("%Leaderboard");
        _lostHand = GetNode<LostHandScreen>("%LostHand");
        _ring = GetNode<HoldRing>("%HoldRing");
        _crosshair = GetNode<Control>("%Crosshair");
        _audio = GetNode<AudioDirector>("%AudioDirector");
        _staff = GetNode<StaffKeys>("%StaffKeys");
        _staff.ResetPressed += OnResetPressed;
        _staff.SkipPressed += OnSkipPressed;
        _staff.MutePressed += AudioDirector.ToggleMute;
        _staff.ClearHeld += OnClearHeld;
        _staff.QuitHeld += OnQuitHeld;
        _log.Load(_store.Load());
        ReportStore();
        if (Enum.TryParse<SisterId>(Launch.Options.Sister, ignoreCase: true, out var sister) && Enum.IsDefined(sister))
        {
            _sister = sister;
        }

        if (IsBossFight)
        {
            _flow.JumpTo(FlowState.Play);
        }
        else if (Enum.TryParse<FlowState>(Launch.Options.Goto, ignoreCase: true, out var state) && Enum.IsDefined(state))
        {
            _flow.JumpTo(state);
        }

        OpenScreen();
    }

    public override void _ExitTree()
    {
        if (_staff != null)
        {
            _staff.ResetPressed -= OnResetPressed;
            _staff.SkipPressed -= OnSkipPressed;
            _staff.MutePressed -= AudioDirector.ToggleMute;
            _staff.ClearHeld -= OnClearHeld;
            _staff.QuitHeld -= OnQuitHeld;
        }
    }

    public override void _Process(double delta)
    {
        if (IsBench && _flow.State == FlowState.Results)
        {
            _flow.JumpTo(FlowState.Play);
            OpenScreen();
        }

        // Enter hands the aim over to a mouse that may lie anywhere, but it means the sister who is chosen now.
        if (_flow.State == FlowState.Select && _router!.PlayerPresent && _router.Source == _lastSource)
        {
            _picker.Update(_router.AimNormalized.X);
        }

        _lastSource = _router!.Source;

        if (_flow is { State: FlowState.Tutorial, IsPaused: false })
        {
            StepTutorial(delta);
        }

        if (_flow.State == FlowState.Initials)
        {
            StepInitials(delta);
        }

        if (_flow.State == FlowState.Play && IsFightOver && !_isStored)
        {
            // Before the last picture of the fight, which staff or a lost tracker may cut short.
            StoreSession(SessionResult.Of(_battle!.Battle!));
        }

        if (_flow.Step(delta, ReadInput(delta)))
        {
            OpenScreen();
        }

        if (_flow.State == FlowState.Attract && _show.Step(delta, _battle!.IsCurtainDown))
        {
            BeginClip();
        }

        _attract!.ShowHints(_router!.HasTracker, _palm.Progress);
        // The hand of the pause needs the middle of the picture for itself.
        _tutorial!.Visible = _flow is { State: FlowState.Tutorial, IsPaused: false };
        _select!.Visible = _flow is { State: FlowState.Select, IsPaused: false };
        _intro!.Visible = _flow is { State: FlowState.Intro, IsPaused: false };
        // Staff can leave a fight that is not over.
        _battle!.IsPaused = _flow.IsPaused || _flow.State is not (FlowState.Attract or FlowState.Play);
        _select.ShowChoice(_picker.Chosen, _router.HasTracker);
        _tutorial.ShowInput(_router.HasTracker);
        if (_flow.State == FlowState.Select)
        {
            _stage!.Choose(_picker.Chosen);
            _audio!.Point(_picker.Chosen);
        }

        // The letter lights up instead, or the mark would hide it.
        _crosshair!.Visible = HasCrosshair && !(_flow.State == FlowState.Initials && RingPlace != null);
        _ring!.Place = RingPlace;
        var progress = _flow.State == FlowState.Initials ? _letterHold.Progress : _confirm.Progress;
        _ring.Progress = progress;
        _audio!.Hold(progress);
        _lostHand!.ShowPatience(_flow.IsPaused, _flow.PatienceLeft);
    }

    private FlowInput ReadInput(double delta)
    {
        var input = new FlowInput
        {
            StartsVisit = _flow.State == FlowState.Attract && StartsVisit(delta),
            Confirmed = _flow.State != FlowState.Attract && Confirms(delta),
            ScreenDone = _flow.State switch
            {
                FlowState.Tutorial => _guide.IsDone,
                FlowState.Initials => _entry.IsDone,
                _ => _battle!.IsCurtainDown
            },
            AbsentSeconds = IsBotPlaying ? 0 : _router!.SecondsSincePresence,
            TrackerDown = _router!.TrackerDown && !IsBotPlaying,
            StaffReset = _wantsReset,
            StaffSkip = _wantsSkip
        };
        if (input.StartsVisit || input.Confirmed && _flow.AcceptsConfirm)
        {
            _audio!.Play(Sound.UiConfirm);
        }

        _wantsReset = false;
        _wantsSkip = false;
        return input;
    }

    private bool StartsVisit(double delta)
    {
        // The hand starts a visit with its palm, a fist says nothing here.
        var isClicked = _confirm.Step(delta, 0, null, _router!.ConfirmPressed);
        if (!_palm.Update(_router.Reading, delta, _router.IsReadingNew, _router.CameUpWhileLooking))
        {
            return isClicked;
        }

        // The raised palm is the first calibration: the aim fits this player from now on.
        _router.ApplyCalibration(ActiveZone.FromHand(_palm.Palm.X, _palm.Palm.Y, _palm.Palm.Size), _palm.Palm.Size);
        return true;
    }

    private void StepTutorial(double delta)
    {
        var aim = _router!.AimNormalized;
        var isMouse = _router.Source == InputSource.Mouse;
        if (_guide.Step(delta, new TutorialInput(_router.Reading, isMouse, aim.X, aim.Y, _router.ShootHeld, _router.ShieldHeld, _router.IsReadingNew)))
        {
            _router.ApplyCalibration(_guide.Zone, _guide.HandSize);
        }

        if (_guide.Cheers > _cheers)
        {
            _audio!.Play(Sound.Ding);
        }

        _cheers = _guide.Cheers;
    }

    private void StepInitials(double delta)
    {
        var aim = _router!.AimNormalized;
        var cell = InitialsEntry.CellAt(aim.X, aim.Y);
        var isHand = _router.Source == InputSource.Gesture && _router.Reading.IsTracked;
        var isClicked = _router.ConfirmPressed && _confirm.AcceptsClicks;
        if (_letterHold.Step(delta, cell, isHand && _router.ShootHeld, isHand && !_router.ShootHeld) || isClicked)
        {
            _entry.Choose(cell);
            _audio!.Play(Sound.UiLetter);
        }

        _entry.Step(delta);
        _initials!.PointAt(cell);
    }

    private void BeginClip()
    {
        // Every time: a new day may have begun since.
        _attract!.ShowScores(_log, DateTime.Now);
        _battle!.Begin(_show.Sister, System.Environment.TickCount, BotProfile.Strong, _show.StartsAt);
    }

    private bool Confirms(double delta)
    {
        if (_flow.State == FlowState.Tutorial)
        {
            // Fists and clicks are what is practised here. Only Enter skips.
            return _confirm.Step(delta, 0, null, _router!.ConfirmPressed && !_router.ShootPressed);
        }

        var target = _flow.State != FlowState.Select ? 0 : _picker.Chosen is { } sister ? (int)sister : HoldToConfirm.NoTarget;
        bool? hand = _router!.Source == InputSource.Gesture && _router.Reading.IsTracked ? _router.ShootHeld : null;
        return _confirm.Step(delta, target, hand, _router.ConfirmPressed, _flow.AcceptsConfirm);
    }

    /// <summary>Runs once when the state has changed.</summary>
    private void OpenScreen()
    {
        if (_shown == FlowState.Initials && _session != null && _entry.Result is { } initials)
        {
            _session = _log.Sign(_session, initials);
            SaveSessions();
        }

        _shown = _flow.State;
        _confirm.Reset();
        // Off first: a reset on the attract screen starts a new look too.
        _router!.LooksForPalm = false;
        _router.LooksForPalm = _flow.State == FlowState.Attract;
        if (_flow.State is not (FlowState.Initials or FlowState.Leaderboard))
        {
            _stage!.Close();
            _battle!.Visible = true;
        }

        switch (_flow.State)
        {
            case FlowState.Attract:
                _show.Restart();
                BeginClip();
                _router.ResetCalibration();
                _palm.Reset();
                break;
            case FlowState.Tutorial:
                _battle!.Clear();
                _guide.Reset();
                break;
            case FlowState.Select:
                _picker.Reset();
                _stage!.OpenForChoice();
                break;
            case FlowState.Intro:
                _sister = _picker.ChosenOr(_log.Plays(SisterId.Tansy, DateTime.Now), _log.Plays(SisterId.Oda, DateTime.Now));
                _intro!.ShowSister(_sister);
                _stage!.OpenFor(_sister, SisterMood.Chosen);
                break;
            case FlowState.Play:
                _session = null;
                _isStored = false;
                _battle!.Begin(_sister, Launch.Options.Seed ?? System.Environment.TickCount, _bot, IsBossFight ? BossSecond : 0);
                break;
            case FlowState.Results when _battle!.Battle is { } battle:
                if (!_isStored)
                {
                    StoreSession(SessionResult.Of(battle));
                }

                _stage!.OpenFor(battle.Sister.Id, SisterAct.After(battle.Outcome) ?? SisterMood.Idle);
                _battle.Visible = false;
                break;
            case FlowState.Initials:
                _entry.Reset();
                _letterHold.Reset();
                break;
            case FlowState.Leaderboard:
                // The board of the day of the fight, also after midnight.
                _leaderboard!.ShowBoard(_log, _session, _session?.At ?? DateTime.Now);
                break;
        }

        _audio!.Open(_flow.State, _sister, _battle!.Battle?.Outcome ?? SessionOutcome.Running);
        _attract!.Visible = _flow.State == FlowState.Attract;
        _hud!.Visible = _flow.State == FlowState.Play;
        _results!.Visible = _flow.State == FlowState.Results;
        _initials!.Visible = _flow.State == FlowState.Initials;
        _leaderboard!.Visible = _flow.State == FlowState.Leaderboard;
    }

    /// <summary>Every finished fight is kept at once, so its score is safe even when the player walks away.</summary>
    private void StoreSession(SessionResult result)
    {
        _isStored = true;
        if (result.Outcome == SessionOutcome.Running || _bot != null)
        {
            // Skipped by the staff, or played by nobody.
            _flow.AsksForInitials = false;
            _results!.ShowResult(result, 0);
            return;
        }

        _session = new SessionRecord(result.Score, result.Sister, result.Outcome, DateTime.Now);
        _log.Add(_session);
        SaveSessions();
        _flow.AsksForInitials = _log.IsOnBoard(_session);
        _results!.ShowResult(result, _log.RankOf(_session));
    }

    private void SaveSessions()
    {
        _store.Save(_log);
        ReportStore();
    }

    private void ReportStore()
    {
        if (_store.Problem != null)
        {
            GD.PushWarning($"Scores: {_store.Problem}");
        }
    }

    private void OnClearHeld()
    {
        // A session may be only in memory, because the disk was in trouble when it ended.
        if ((_log.Sessions.Count > 0 && !_store.Save(_log)) || !_store.SetAside(DateTime.Now))
        {
            ReportStore();
            return;
        }

        _log.Clear();
        _session = null;
        _attract!.ShowScores(_log, DateTime.Now);
        _leaderboard!.ShowBoard(_log, null, DateTime.Now);
    }

    /// <summary>The launcher starts the game again after every other exit code (docs/BOOTH.md section 7).</summary>
    private void OnQuitHeld() => GetTree().Quit(QuitExitCode);

    private void OnResetPressed() => _wantsReset = true;

    private void OnSkipPressed() => _wantsSkip = true;
}
