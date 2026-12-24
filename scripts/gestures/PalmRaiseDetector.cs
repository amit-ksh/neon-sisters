using System;

namespace NeonSisters.Gestures;

/// <summary>
/// Notices somebody who raises an open palm to start a visit (docs/BOOTH.md section 1). Hanging or crossed arms do not
/// count, and neither does a palm that was already up when the attract screen began: the last player's resting hand.
/// </summary>
public sealed class PalmRaiseDetector
{
    public const double HoldSeconds = 0.8;

    /// <summary>How far the palm may drift meanwhile, in picture heights.</summary>
    public const double SteadyRadius = 0.06;

    /// <summary>After <see cref="Reset"/> no palm may be up for this long before one counts.</summary>
    public const double ClearSeconds = 0.5;

    /// <summary>The tracker may miss the palm for this long without starting over.</summary>
    public const double GapSeconds = 0.15;

    private bool _isArmed;
    private double _missingFor;
    private double _heldFor;
    private double _unproven;
    private HandReading _start;

    /// <summary>The palm as it is held up now. After success it is the first calibration of this player.</summary>
    public HandReading Palm { get; private set; }

    /// <summary>0 to 1 while a palm is held up.</summary>
    public double Progress => Math.Clamp(_heldFor / HoldSeconds, 0, 1);

    /// <summary>Call every frame. Returns true once a raised palm was held long enough.</summary>
    /// <param name="reading">The hand with the aim.</param>
    /// <param name="deltaSeconds">Time since the last call.</param>
    /// <param name="isNew">The reading is from a new picture. Time counts only when a later picture proves it.</param>
    /// <param name="cameUp">This hand was raised since the attract screen began, whatever others are still up.</param>
    public bool Update(HandReading reading, double deltaSeconds, bool isNew = true, bool cameUp = false)
    {
        if (!reading.IsRaisedPalm)
        {
            _missingFor += deltaSeconds;
            _isArmed |= _missingFor >= ClearSeconds;
            _heldFor = _missingFor > GapSeconds ? 0 : _heldFor;
            _unproven = 0;
            return false;
        }

        _missingFor = 0;
        if (!_isArmed && !cameUp)
        {
            return false;
        }

        if (_heldFor <= 0 || HasMoved(reading))
        {
            _start = reading;
            _heldFor = 0;
        }

        Palm = reading;
        _unproven += deltaSeconds;
        if (isNew)
        {
            _heldFor += _unproven;
            _unproven = 0;
        }

        return _heldFor >= HoldSeconds;
    }

    /// <summary>Call when the attract screen begins.</summary>
    public void Reset()
    {
        _isArmed = false;
        _missingFor = 0;
        _heldFor = 0;
        _unproven = 0;
    }

    private bool HasMoved(HandReading reading)
    {
        var dx = (reading.X - _start.X) * HandGeometry.PictureAspect;
        var dy = reading.Y - _start.Y;
        return dx * dx + dy * dy > SteadyRadius * SteadyRadius;
    }
}
