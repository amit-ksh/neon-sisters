using System;

namespace NeonSisters.Gestures;

/// <summary>
/// Waits for a steady hand and derives the player's <see cref="ActiveZone"/> from it (docs/GESTURES.md section 5).
/// Never blocks: after a while it takes the last seen hand, or gives up. An arm that hangs down does not count.
/// </summary>
public sealed class CalibrationTracker
{
    public const double SteadySeconds = 0.8;
    public const double GiveUpSeconds = 5.0;

    /// <summary>How far a steady hand may drift, in picture heights.</summary>
    public const double SteadyRadius = 0.03;

    private bool _hasAnchor;
    private HandReading _anchor;
    private HandReading _lastSeen;
    private double _steadyFor;
    private double _elapsed;

    public bool IsDone { get; private set; }

    /// <summary>True when <see cref="Zone"/> and <see cref="HandSize"/> are good to use. False when no hand was seen at all.</summary>
    public bool HasResult { get; private set; }

    public ActiveZone Zone { get; private set; }
    public float HandSize { get; private set; }
    public double Progress => IsDone ? 1 : Math.Clamp(_steadyFor / SteadySeconds, 0, 1);

    public void Update(HandReading reading, double deltaSeconds)
    {
        if (IsDone)
        {
            return;
        }

        _elapsed += deltaSeconds;
        if (!reading.IsTracked || reading.IsLowered)
        {
            _hasAnchor = false;
            _steadyFor = 0;
        }
        else
        {
            _lastSeen = reading;
            if (!_hasAnchor || HasMoved(reading))
            {
                _hasAnchor = true;
                _anchor = reading;
                _steadyFor = 0;
            }
            else
            {
                _steadyFor += deltaSeconds;
            }
        }

        if (_steadyFor >= SteadySeconds)
        {
            Finish(_anchor);
        }
        else if (_elapsed >= GiveUpSeconds)
        {
            Finish(_lastSeen);
        }
    }

    public void Reset()
    {
        IsDone = false;
        HasResult = false;
        HandSize = 0;
        _hasAnchor = false;
        _lastSeen = default;
        _steadyFor = 0;
        _elapsed = 0;
    }

    private void Finish(HandReading hand)
    {
        IsDone = true;
        HasResult = hand.IsTracked;
        if (HasResult)
        {
            HandSize = hand.Size;
            Zone = ActiveZone.FromHand(hand.X, hand.Y, hand.Size);
        }
    }

    private bool HasMoved(HandReading reading)
    {
        var dx = (reading.X - _anchor.X) * HandGeometry.PictureAspect;
        var dy = reading.Y - _anchor.Y;
        return dx * dx + dy * dy > SteadyRadius * SteadyRadius;
    }
}
