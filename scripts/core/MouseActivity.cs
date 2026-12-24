using System;

namespace NeonSisters.Core;

/// <summary>
/// Tells real mouse use from a shaken table: small movements must add up to a short travel before they count,
/// and forgotten travel drains away.
/// </summary>
public sealed class MouseActivity
{
    public const double TravelToCountPixels = 12.0;
    private const double DrainPixelsPerSecond = 24.0;

    private double _travel;
    private bool _pressed;

    public void AddMotion(double pixels) => _travel += Math.Abs(pixels);

    public void AddPress() => _pressed = true;

    /// <summary>Call once per frame. Returns true when the mouse or keyboard was really used since the last call.</summary>
    public bool Consume(double deltaSeconds)
    {
        var used = _pressed || _travel >= TravelToCountPixels;
        _pressed = false;
        _travel = used ? 0 : Math.Max(0, _travel - DrainPixelsPerSecond * deltaSeconds);
        return used;
    }
}
