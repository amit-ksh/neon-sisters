using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>One painted lump of a broken machine in battle coordinates.</summary>
public struct Scrap
{
    /// <summary>Which mesh: see MachineSketches.Scrap.</summary>
    public int Shape;
    public Vector3 Colour;
    public Vector3 Place;
    public Vector3 Velocity;
    public Vector3 Axis;
    public float Angle;
    public float Spin;
    public float Size;
    public double SecondsLeft;

    public readonly bool IsVisible => SecondsLeft > 0;

    /// <summary>It shrinks away at the end instead of fading, as paint does not fade.</summary>
    public readonly float Scale => Size * (SecondsLeft < ScrapPile.ShrinkSeconds ? (float)(SecondsLeft / ScrapPile.ShrinkSeconds) : 1);
}
