using System;
using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>Bends an arm or a leg so that its end is where it should be.</summary>
public static class Limb
{
    /// <summary>The place of the elbow or the knee.</summary>
    /// <param name="root">Shoulder or hip.</param>
    /// <param name="end">Hand or foot.</param>
    /// <param name="upper">Length of the upper part.</param>
    /// <param name="lower">Length of the lower part.</param>
    /// <param name="bend">The way the joint points.</param>
    public static Vector3 Joint(Vector3 root, Vector3 end, float upper, float lower, Vector3 bend)
    {
        var way = end - root;
        // Too far or too near: the parts are stretched or squeezed a little instead of breaking.
        var length = Math.Clamp(way.Length(), 1e-3f, float.MaxValue);
        var along = way / length;
        var reach = Math.Clamp(length, MathF.Abs(upper - lower) + 1e-3f, upper + lower - 1e-3f);
        var near = (upper * upper - lower * lower + reach * reach) / (2 * reach);
        var out2 = MathF.Max(0, upper * upper - near * near);
        var side = bend - along * Vector3.Dot(bend, along);
        side = side.LengthSquared() > 1e-8f ? Vector3.Normalize(side) : Vector3.Normalize(Vector3.Cross(along, Vector3.UnitX + Vector3.UnitZ));
        return root + along * (near * length / reach) + side * MathF.Sqrt(out2);
    }
}
