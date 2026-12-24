using System;

namespace NeonSisters.Gameplay;

/// <summary>
/// How fast time runs in the fight: it stands still for a moment after a heavy blow (hit-stop) and runs slowly when the
/// boss falls. Only the fight follows it, never the input or the interface.
/// </summary>
public sealed class TimeFeel
{
    public const double LongestHold = 0.06;

    /// <summary>From the start of one hold to the next: many small ones would feel like a slow computer.</summary>
    public const double HoldSpacing = 0.6;

    /// <summary>Speed of the slow motion.</summary>
    public const double SlowSpeed = 0.3;

    private double _holdLeft;
    private double _sinceHold = double.PositiveInfinity;
    private double _slowLeft;

    /// <summary>Real seconds that the slow motion still lasts.</summary>
    public double SlowLeft => _slowLeft;

    /// <summary>Length of this frame for effects and bodies, which go on moving during a hold.</summary>
    public double PictureSeconds { get; private set; }

    /// <summary>Length of this frame for the fight itself.</summary>
    public double FightSeconds { get; private set; }

    public void Hold(double seconds)
    {
        if (_sinceHold >= HoldSpacing)
        {
            _holdLeft = Math.Min(seconds, LongestHold);
            _sinceHold = 0;
        }
    }

    public void SlowDown(double seconds) => _slowLeft = seconds;

    /// <summary>Call once for each frame of the fight, not while it is paused.</summary>
    public void Step(double deltaSeconds)
    {
        _sinceHold += deltaSeconds;
        var slow = Math.Min(_slowLeft, deltaSeconds);
        _slowLeft -= slow;
        PictureSeconds = slow * SlowSpeed + deltaSeconds - slow;
        // A hold lasts real seconds, also in slow motion. One that ends within a frame gives back the rest of it.
        var held = Math.Min(_holdLeft, deltaSeconds);
        _holdLeft -= held;
        FightSeconds = held < deltaSeconds ? PictureSeconds * (1 - held / deltaSeconds) : 0;
    }

    /// <summary>The fight is paused: nothing moves in this frame.</summary>
    public void Rest()
    {
        PictureSeconds = 0;
        FightSeconds = 0;
    }

    public void Reset()
    {
        _holdLeft = 0;
        _slowLeft = 0;
        _sinceHold = double.PositiveInfinity;
        Rest();
    }
}
