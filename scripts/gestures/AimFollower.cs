using System;

namespace NeonSisters.Gestures;

/// <summary>
/// Moves the crosshair on every rendered frame although hand packets arrive at 15–30 per second:
/// frame-rate independent exponential easing toward the newest filtered aim.
/// </summary>
public sealed class AimFollower
{
    public const double RatePerSecond = 30.0;

    private bool _hasTarget;
    private double _targetX;
    private double _targetY;

    public double X { get; private set; } = 0.5;
    public double Y { get; private set; } = 0.5;

    /// <summary>Sets the newest aim. The first one after a reset is taken at once.</summary>
    public void SetTarget(double x, double y)
    {
        _targetX = x;
        _targetY = y;
        if (_hasTarget)
        {
            return;
        }

        _hasTarget = true;
        X = x;
        Y = y;
    }

    public void Step(double deltaSeconds)
    {
        if (!_hasTarget)
        {
            return;
        }

        var share = 1 - Math.Exp(-RatePerSecond * deltaSeconds);
        X += (_targetX - X) * share;
        Y += (_targetY - Y) * share;
    }

    /// <summary>Stays where it is until the next target, then starts there.</summary>
    public void Reset() => _hasTarget = false;
}
