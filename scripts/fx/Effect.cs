using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>One drawn effect in battle coordinates.</summary>
public struct Effect
{
    public Drawing Drawing;
    public EffectPaint Paint;
    public Vector3 Place;
    public Vector3 Velocity;

    /// <summary>From the middle of the cell to its edge, in metres.</summary>
    public float Size;

    /// <summary>Metres a second that it grows.</summary>
    public float Growth;

    /// <summary>Radians, against the clock.</summary>
    public float Roll;

    /// <summary>Half of a streak: from its middle to its head. Zero for effects that face the viewer.</summary>
    public Vector3 Along;

    /// <summary>It lies on the street instead of facing the viewer.</summary>
    public bool IsFlat;

    /// <summary>
    /// Its size says how far a blow reaches, so it is never drawn smaller. Where it would be too much light, it is dull.
    /// </summary>
    public bool ShowsReach;

    /// <summary>It is seen through everything: only for danger.</summary>
    public bool IsOnTop;

    /// <summary>Seconds since it began. Below zero it has not begun yet.</summary>
    public double Age;

    public readonly bool IsVisible => Age >= 0 && Age < Drawing.Seconds;
    public readonly int Cell => Drawing.CellAt(Age);
}
