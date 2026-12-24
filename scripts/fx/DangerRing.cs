using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>The alarm red scribble that closes on somebody who is about to attack.</summary>
public static class DangerRing
{
    /// <summary>From the middle of the cell to the line, as a share of the cell.</summary>
    private const float Line = 0.84f;

    /// <param name="place">The attacker.</param>
    /// <param name="radius">Of the ring, in metres.</param>
    /// <param name="seconds">Since the attack was announced.</param>
    public static Effect At(Vector3 place, float radius, double seconds) => new()
    {
        Drawing = Drawing.Danger, Paint = EffectPaint.Alarm, Place = place, Size = radius / Line, IsOnTop = true, Age = seconds
    };
}
