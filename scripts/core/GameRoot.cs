using System;
using Godot;
using NeonSisters.Gameplay;
using NeonSisters.Gestures;
using NeonSisters.UI;

namespace NeonSisters.Core;

/// <summary>Root of the game: feeds <see cref="GameFlow"/> with input and shows the screen that belongs to its state.</summary>
public partial class GameRoot : Node
{
    /// <summary>--goto=boss starts here: the end of the last rail move, so the Foreman comes in two seconds.</summary>
    private const double BossSecond = 58;

    // Initials and leaderboard come with build step 8.
    private readonly GameFlow _flow = new(FlowState.Initials, FlowState.Leaderboard);
    private readonly PalmRaiseDetector _palm = new();
    private readonly ScreenConfirm _confirm = new();
    private readonly AttractShow _show = new();
    private readonly TutorialGuide _guide = new();
    private readonly SisterPicker _picker = new();
    private readonly BotProfile? _bot = BotProfile.Named(Launch.Options.Bot ?? "");
    private readonly int[] _plays = new int[Enum.GetValues<SisterId>().Length];
    private InputRouter? _router;
    private StaffKeys? _staff;
    private BattleView? _battle;
    private AttractScreen? _attract;
    private TutorialScreen? _tutorial;
    private SelectScreen? _select;
    private IntroScreen? _intro;
    private Hud? _hud;
    private ResultsScreen? _results;
    private LostHandScreen? _lostHand;
    private HoldRing? _ring;
    private Control? _crosshair;
    private SisterId _sister;
    private InputSource _lastSource;
    private bool _wantsReset;
    private bool _wantsSkip;

    public FlowState State => _flow.State;

    /// <summary>For the state log.</summary>
    public TutorialGuide Tutorial => _guide;

    private static bool IsBossFight => string.Equals(Launch.Options.Goto, "boss", StringComparison.OrdinalIgnoreCase);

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
        _intro = GetNode<IntroScreen>("%Intro");
        _hud = GetNode<Hud>("%Hud");
        _results = GetNode<ResultsScreen>("%Results");
        _lostHand = GetNode<LostHandScreen>("%LostHand");
        _ring = GetNode<HoldRing>("%HoldRing");
        _crosshair = GetNode<Control>("%Crosshair");
        _staff = GetNode<StaffKeys>("%StaffKeys");
        _staff.ResetPressed += OnResetPressed;
        _staff.SkipPressed += OnSkipPressed;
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
        }
    }

    public override void _Process(double delta)
    {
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

        if (_flow.Step(delta, ReadInput(delta)))
        {
            OpenScreen();
        }

        if (_flow.State == FlowState.Attract && _show.Step(delta, IsFightOver))
        {
            BeginClip();
        }

        _attract!.ShowHints(_router!.HasTracker, _palm.Progress);
        _tutorial!.Visible = _flow is { State: FlowState.Tutorial, IsPaused: false };
        // Staff can leave a fight that is not over.
        _battle!.IsPaused = _flow.IsPaused || _flow.State is not (FlowState.Attract or FlowState.Play);
        _select!.ShowChoice(_picker.Chosen);
        _ring!.Progress = _confirm.Progress;
        _lostHand!.ShowPatience(_flow.IsPaused, _flow.PatienceLeft);
    }

    private FlowInput ReadInput(double delta)
    {
        var input = new FlowInput
        {
            StartsVisit = _flow.State == FlowState.Attract && StartsVisit(delta),
            Confirmed = _flow.State != FlowState.Attract && Confirms(delta),
            ScreenDone = _flow.State == FlowState.Tutorial ? _guide.IsDone : _flow.State == FlowState.Play && IsFightOver,
            AbsentSeconds = IsBotPlaying ? 0 : _router!.SecondsSincePresence,
            TrackerDown = _router!.TrackerDown && !IsBotPlaying,
            StaffReset = _wantsReset,
            StaffSkip = _wantsSkip
        };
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
    }

    private void BeginClip() => _battle!.Begin(_show.Sister, System.Environment.TickCount, BotProfile.Strong, _show.StartsAt);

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
        _confirm.Reset();
        // Off first: a reset on the attract screen starts a new look too.
        _router!.LooksForPalm = false;
        _router.LooksForPalm = _flow.State == FlowState.Attract;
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
                break;
            case FlowState.Intro:
                _sister = _picker.ChosenOr(_plays[(int)SisterId.Tansy], _plays[(int)SisterId.Oda]);
                _intro!.ShowSister(_sister);
                break;
            case FlowState.Play:
                _plays[(int)_sister]++;
                _battle!.Begin(_sister, Launch.Options.Seed ?? System.Environment.TickCount, _bot, IsBossFight ? BossSecond : 0);
                break;
            case FlowState.Results when _battle!.Battle is { } battle:
                _results!.ShowResult(SessionResult.Of(battle));
                break;
        }

        _attract!.Visible = _flow.State == FlowState.Attract;
        _select!.Visible = _flow.State == FlowState.Select;
        _intro!.Visible = _flow.State == FlowState.Intro;
        _hud!.Visible = _flow.State == FlowState.Play;
        _results!.Visible = _flow.State == FlowState.Results;
        _crosshair!.Visible = _flow.State is FlowState.Tutorial or FlowState.Select or FlowState.Play or FlowState.Initials && !IsBotPlaying;
        _ring!.FollowsAim = _crosshair.Visible;
    }

    private void OnResetPressed() => _wantsReset = true;

    private void OnSkipPressed() => _wantsSkip = true;
}
