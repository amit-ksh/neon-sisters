using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>A small light without a shadow.</summary>
/// <param name="Place">In the beat it belongs to.</param>
/// <param name="Hex">Its colour.</param>
/// <param name="Energy">How bright.</param>
/// <param name="Range">How far, in metres.</param>
/// <param name="IsSpare">The low quality tier does without it.</param>
public readonly record struct StreetLamp(Vector3 Place, string Hex, float Energy, float Range, bool IsSpare = false);
