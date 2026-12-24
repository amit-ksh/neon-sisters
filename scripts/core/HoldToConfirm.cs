using System;

namespace NeonSisters.Core;

/// <summary>
/// Point at something and hold the fist until a ring is full (docs/GESTURES.md section 1). The hand must have been open
/// for a moment first, so a fist left over from the fight or from the last choice never confirms anything.
/// </summary>
public sealed class HoldToConfirm
{
    public const double DefaultHoldSeconds = 0.7;

    /// <summary>The hand must be open this long on a new screen and after each choice.</summary>
    public const double OpenSeconds = 0.15;

    /// <summary>The aim must rest on the target this long before the ring starts.</summary>
    public const double OnsetSeconds = 0.15;
    public const int NoTarget = -1;

    private readonly double _holdSeconds;
    private bool _isArmed;
    private double _openFor;
    private double _onTargetFor;
    private double _heldFor;

    public HoldToConfirm(double holdSeconds = DefaultHoldSeconds) => _holdSeconds = holdSeconds;

    public int Target { get; private set; } = NoTarget;

    /// <summary>0 to 1: how full the ring is.</summary>
    public double Progress => Math.Clamp(_heldFor / _holdSeconds, 0, 1);

    /// <summary>Returns true once, when the ring is full.</summary>
    /// <param name="deltaSeconds">Time since the last call.</param>
    /// <param name="target">What the player points at, or <see cref="NoTarget"/>.</param>
    /// <param name="isHeld">The fist is closed.</param>
    /// <param name="isOpen">A hand is there and it is not a fist. A lost hand is neither held nor open.</param>
    public bool Step(double deltaSeconds, int target, bool isHeld, bool isOpen)
    {
        if (target != Target)
        {
            Target = target;
            _onTargetFor = 0;
            _heldFor = 0;
        }

        _onTargetFor += deltaSeconds;
        _openFor = isOpen ? _openFor + deltaSeconds : 0;
        _isArmed |= _openFor >= OpenSeconds;
        if (!isHeld || !_isArmed || target == NoTarget)
        {
            _heldFor = 0;
            return false;
        }

        if (_onTargetFor >= OnsetSeconds)
        {
            _heldFor += deltaSeconds;
        }

        if (_heldFor < _holdSeconds)
        {
            return false;
        }

        Reset();
        return true;
    }

    /// <summary>Call when a screen opens.</summary>
    public void Reset()
    {
        Target = NoTarget;
        _isArmed = false;
        _openFor = 0;
        _onTargetFor = 0;
        _heldFor = 0;
    }
}
