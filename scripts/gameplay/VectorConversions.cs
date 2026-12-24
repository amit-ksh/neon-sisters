namespace NeonSisters.Gameplay;

/// <summary>Between the simulation's vectors and Godot's. Both use the same axes.</summary>
public static class VectorConversions
{
    public static Godot.Vector3 ToGodot(this System.Numerics.Vector3 value) => new(value.X, value.Y, value.Z);

    public static System.Numerics.Vector3 ToNumerics(this Godot.Vector3 value) => new(value.X, value.Y, value.Z);
}
