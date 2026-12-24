using System;

namespace NeonSisters.Gameplay;

/// <summary>
/// Timing of an attack that repeats while the fist is closed and may land a little later than it starts.
/// A press shortly before the weapon is ready is remembered, so no click is lost.
/// </summary>
public sealed class Weapon
{
    private const double Epsilon = 1e-9;

    private readonly double _attackSeconds;
    private readonly double _impactDelaySeconds;
    private double _untilReady;
    private double _untilImpact = double.PositiveInfinity;
    private double _bufferedFor;
    private bool _wasHeld;

    public Weapon(double attackSeconds, double impactDelaySeconds)
    {
        _attackSeconds = attackSeconds;
        _impactDelaySeconds = impactDelaySeconds;
    }

    /// <summary>True in the step in which an attack starts.</summary>
    public bool Started { get; private set; }

    /// <summary>True in the step in which an attack lands.</summary>
    public bool Landed { get; private set; }

    /// <summary>0 to 1: how ready the next attack is.</summary>
    public double Readiness => Math.Clamp(1 - _untilReady / _attackSeconds, 0, 1);

    /// <param name="deltaSeconds">Time since the last call.</param>
    /// <param name="isHeld">The fist is closed.</param>
    /// <param name="isGuarding">The palm is open: no attack starts, and an earlier press is forgotten.</param>
    public void Step(double deltaSeconds, bool isHeld, bool isGuarding = false)
    {
        var held = isHeld && !isGuarding;
        _bufferedFor = held && !_wasHeld ? Tuning.AttackBufferSeconds : isGuarding ? 0 : _bufferedFor - deltaSeconds;
        _wasHeld = held;
        _untilReady -= deltaSeconds;
        _untilImpact -= deltaSeconds;
        Started = _untilReady <= Epsilon && (held || _bufferedFor > 0);
        if (Started)
        {
            // While it repeats, carry the rest over, so 8 shots a second stay 8 at 60 steps a second.
            _untilReady = (_untilReady > -deltaSeconds ? _untilReady : 0) + _attackSeconds;
            _untilImpact = _impactDelaySeconds;
            _bufferedFor = 0;
        }

        Landed = _untilImpact <= Epsilon;
        if (Landed)
        {
            _untilImpact = double.PositiveInfinity;
        }
    }
}
