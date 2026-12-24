using System;
using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>Shakes the picture after a heavy blow. It grows with the square of what is stored, and falls off by itself.</summary>
public sealed class Shake
{
    /// <summary>Degrees of nodding, turning and rolling at the most.</summary>
    public static readonly Vector3 Most = new(0.7f, 0.8f, 1.1f);

    private const double FallPerSecond = 1.5;

    private double _seconds;

    /// <summary>0 to 1.</summary>
    public double Trauma { get; private set; }

    /// <summary>Degrees around x, y and z.</summary>
    public Vector3 Angles
    {
        get
        {
            var strength = (float)(Trauma * Trauma);
            var time = (float)(_seconds % 600);
            return strength * Most * new Vector3(Wave(time, 47, 0), Wave(time, 41, 2.1f), Wave(time, 36, 4.4f));
        }
    }

    public void Add(double trauma) => Trauma = Math.Min(1, Trauma + trauma);

    public void Step(double deltaSeconds)
    {
        _seconds += deltaSeconds;
        Trauma = Math.Max(0, Trauma - FallPerSecond * deltaSeconds);
    }

    public void Reset() => Trauma = 0;

    private static float Wave(float time, float speed, float phase) =>
        0.6f * MathF.Sin(time * speed + phase) + 0.4f * MathF.Sin(time * speed * 0.57f + phase * 1.7f);
}
