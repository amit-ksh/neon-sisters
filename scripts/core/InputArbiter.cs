using System;

namespace NeonSisters.Core;

/// <summary>
/// Decides whether the hand or the mouse is in charge, and how long the player has been gone.
/// The hand stays in charge after it is lost until the mouse is really used, so the aim does not jump to
/// wherever the mouse happens to lie.
/// </summary>
public sealed class InputArbiter
{
    public const double MouseOverrideSeconds = 2.0;

    /// <summary>Mouse players may pause this long before they count as gone (docs/BOOTH.md section 5).</summary>
    public const double MouseIdleGraceSeconds = 19.0;

    /// <summary>No packets at all for this long means trouble with the tracker, not a missing player.</summary>
    public const double TrackerDownSeconds = 1.0;

    /// <summary>How long the player is given while the tracker starts again.</summary>
    public const double TrackerGraceSeconds = 20.0;

    private readonly double _handLostSeconds;
    private double _sinceMouse = double.PositiveInfinity;
    private double _sinceHand = double.PositiveInfinity;
    private double _trackerDownFor;

    /// <param name="handLostSeconds">How long a hand has already been missing when it is reported as lost.</param>
    public InputArbiter(double handLostSeconds = 0) => _handLostSeconds = handLostSeconds;

    public InputSource Source { get; private set; } = InputSource.Mouse;

    /// <summary>The hand is in charge, but the tracker has gone silent.</summary>
    public bool TrackerDown => Source == InputSource.Gesture && _trackerDownFor > 0;

    /// <summary>
    /// 0 while the player is there, otherwise how long they have been gone. Infinite before the first input. The hand and
    /// the mouse both count, whoever is in charge: a hand that only passes by must not end the visit of a mouse player.
    /// </summary>
    public double AbsentSeconds => Math.Min(_sinceHand, Math.Max(0, _sinceMouse - MouseIdleGraceSeconds));

    public bool IsPresent => AbsentSeconds <= 0;

    /// <summary>Call once per frame. Returns true when the source changed.</summary>
    /// <param name="handTracked">The player's hand is visible.</param>
    /// <param name="mouseUsed">The mouse or a game key was really used since the last call.</param>
    /// <param name="secondsSincePacket">Age of the newest tracker packet.</param>
    /// <param name="deltaSeconds">Time since the last call.</param>
    public bool Update(bool handTracked, bool mouseUsed, double secondsSincePacket, double deltaSeconds)
    {
        _sinceMouse = mouseUsed ? 0 : _sinceMouse + deltaSeconds;
        _trackerDownFor = secondsSincePacket >= TrackerDownSeconds ? _trackerDownFor + deltaSeconds : 0;
        if (handTracked)
        {
            _sinceHand = 0;
        }
        else if (_sinceHand <= 0)
        {
            _sinceHand = _handLostSeconds + deltaSeconds;
        }
        else if (_trackerDownFor is <= 0 or > TrackerGraceSeconds)
        {
            _sinceHand += deltaSeconds;
        }

        var next = Source;
        if (_sinceMouse <= MouseOverrideSeconds)
        {
            next = InputSource.Mouse;
        }
        else if (handTracked)
        {
            next = InputSource.Gesture;
        }

        if (next == Source)
        {
            return false;
        }

        Source = next;
        return true;
    }
}
