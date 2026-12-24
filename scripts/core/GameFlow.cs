using System;

namespace NeonSisters.Core;

/// <summary>
/// The booth loop as a state machine (docs/BOOTH.md section 1). It only decides when the screen changes and when
/// everything waits for the player; GameRoot shows the screens.
/// </summary>
public sealed class GameFlow
{
    public const double TutorialSeconds = 15.0;
    public const double SelectSeconds = 20.0;
    public const double IntroSeconds = 2.5;
    public const double ResultsSeconds = 6.0;
    public const double InitialsSeconds = 20.0;
    public const double LeaderboardSeconds = 8.0;

    /// <summary>The results cannot be skipped earlier, so nobody misses their score by accident.</summary>
    public const double ResultsSkipSeconds = 1.5;

    /// <summary>A player who is gone this long pauses the game.</summary>
    public const double PauseSeconds = 1.0;

    /// <summary>A player who is gone this long has left.</summary>
    public const double GoneSeconds = 5.0;

    /// <summary>A player who comes back gets this long before the game goes on.</summary>
    public const double ResumeSeconds = 0.5;

    private readonly FlowState[] _missing;
    private double _backFor;
    private double _goneFor;
    private double _openFor;

    /// <param name="missing">Screens that are not built yet. They are skipped.</param>
    public GameFlow(params FlowState[] missing) => _missing = missing;

    public FlowState State { get; private set; } = FlowState.Attract;
    public double StateSeconds { get; private set; }

    /// <summary>Set by the results: only a score for today's board asks for initials.</summary>
    public bool AsksForInitials { get; set; }

    /// <summary>The player is missing: hold everything and ask for a hand.</summary>
    public bool IsPaused { get; private set; }

    /// <summary>1 when the pause begins, 0 when the visit ends without the player.</summary>
    public double PatienceLeft { get; private set; } = 1;

    /// <summary>True while a held fist, a click or Enter means something on this screen.</summary>
    public bool AcceptsConfirm => !IsPaused && State switch
    {
        FlowState.Tutorial or FlowState.Select or FlowState.Leaderboard => true,
        FlowState.Results => StateSeconds >= ResultsSkipSeconds,
        _ => false
    };

    /// <summary>Returns true when <see cref="State"/> changed.</summary>
    public bool Step(double deltaSeconds, in FlowInput input)
    {
        if (input.StaffReset)
        {
            return Enter(FlowState.Attract);
        }

        if (input.StaffSkip)
        {
            return Enter(Next());
        }

        // Nobody can be away for longer than the screen is open: staff may have come here without a player.
        _openFor += deltaSeconds;
        var absent = Math.Min(input.AbsentSeconds, _openFor);
        if (State == FlowState.Play && input.ScreenDone)
        {
            // A fight that is over counts, whoever has left since.
            return Enter(Next());
        }

        if (State is FlowState.Tutorial or FlowState.Select or FlowState.Intro or FlowState.Play)
        {
            WaitForPlayer(deltaSeconds, absent, input.TrackerDown);
            if (absent > 0 && _goneFor >= GoneSeconds)
            {
                return Enter(FlowState.Attract);
            }

            if (IsPaused)
            {
                return false;
            }
        }

        StateSeconds += deltaSeconds;
        return IsFinished(input, absent) && Enter(Next());
    }

    /// <summary>Goes to a state without the ones before it (command line and tests).</summary>
    public void JumpTo(FlowState state) => Enter(state);

    private void WaitForPlayer(double deltaSeconds, double absent, bool trackerDown)
    {
        // A hand that comes and goes is not back. During a pause the clock runs until the game goes on.
        var isWaiting = IsPaused && !trackerDown;
        _goneFor = Math.Max(absent, IsPaused ? _goneFor : 0) + (isWaiting && absent < _goneFor ? deltaSeconds : 0);
        PatienceLeft = absent > 0 ? Math.Clamp((GoneSeconds - _goneFor) / (GoneSeconds - PauseSeconds), 0, 1) : 1;
        if (trackerDown || absent >= PauseSeconds)
        {
            IsPaused = true;
            _backFor = 0;
        }
        else if (IsPaused)
        {
            _backFor = absent > 0 ? 0 : _backFor + deltaSeconds;
            IsPaused = _backFor < ResumeSeconds;
        }
    }

    private bool IsFinished(in FlowInput input, double absent) => State switch
    {
        FlowState.Attract => input.StartsVisit,
        FlowState.Tutorial => input.ScreenDone || input.Confirmed || StateSeconds >= TutorialSeconds,
        FlowState.Select => input.Confirmed || StateSeconds >= SelectSeconds,
        FlowState.Intro => StateSeconds >= IntroSeconds,
        FlowState.Play => false,
        FlowState.Results => (input.Confirmed && AcceptsConfirm) || StateSeconds >= ResultsSeconds,
        FlowState.Initials => input.ScreenDone || absent >= GoneSeconds || StateSeconds >= InitialsSeconds,
        _ => input.Confirmed || StateSeconds >= LeaderboardSeconds
    };

    private FlowState Next()
    {
        var next = State;
        do
        {
            next = Following(next);
        }
        while (Array.IndexOf(_missing, next) >= 0);

        return next;
    }

    private FlowState Following(FlowState state) => state switch
    {
        FlowState.Results when !AsksForInitials => FlowState.Leaderboard,
        FlowState.Leaderboard => FlowState.Attract,
        _ => state + 1
    };

    private bool Enter(FlowState state)
    {
        State = state;
        StateSeconds = 0;
        _openFor = 0;
        _goneFor = 0;
        IsPaused = false;
        PatienceLeft = 1;
        return true;
    }
}
