namespace NeonSisters.Gameplay;

/// <summary>One enemy of the spawn table.</summary>
/// <param name="Second">When it comes at the earliest.</param>
/// <param name="Kind">Which machine.</param>
/// <param name="Distance">Where a runner starts, or the spot a lamplugger floats to.</param>
/// <param name="Lane">1 to 5, from left to right.</param>
public readonly record struct SpawnOrder(double Second, EnemyKind Kind, float Distance, int Lane);
