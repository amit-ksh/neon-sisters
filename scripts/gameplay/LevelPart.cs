namespace NeonSisters.Gameplay;

/// <summary>One stretch of the level: a beat with enemies, or the rail move after it.</summary>
/// <param name="Beat">1 to 3.</param>
/// <param name="IsRail">The camera travels to the next beat. Nobody attacks, and a pip comes back.</param>
/// <param name="Start">Second of the session at which it begins.</param>
/// <param name="End">Second at which the next one begins.</param>
/// <param name="HasForeman">The boss comes at its start.</param>
public sealed record LevelPart(int Beat, bool IsRail, double Start, double End, bool HasForeman = false);
