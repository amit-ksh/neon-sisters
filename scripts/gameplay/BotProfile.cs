using System;

namespace NeonSisters.Gameplay;

/// <summary>How well a simulated player plays (docs/GDD.md section 11).</summary>
/// <param name="HitShare">Share of Tansy's rivets that hit a clatterpail 12 m away.</param>
/// <param name="ReactionSeconds">From the moment something shows until the player does something about it.</param>
/// <param name="GuardShare">Share of the attacks for which the palm goes up.</param>
public sealed record BotProfile(double HitShare, double ReactionSeconds, double GuardShare)
{
    public static readonly BotProfile Weak = new(0.35, 0.60, 0.30);
    public static readonly BotProfile Average = new(0.55, 0.42, 0.60);
    public static readonly BotProfile Strong = new(0.80, 0.28, 0.90);

    private const double MeasuredAtMetres = 12;

    /// <summary>
    /// Spread of the aim error in radians, sideways as well as up and down. Both are normally distributed, so the share of
    /// shots that end within r of the target is 1 - exp(-r² / 2 spread²).
    /// </summary>
    public double AimError =>
        (EnemyStats.Clatterpail.Radius + SisterStats.Tansy.Reach) / MeasuredAtMetres / Math.Sqrt(-2 * Math.Log(1 - HitShare));

    /// <summary>The profile with that name on the command line, or null.</summary>
    public static BotProfile? Named(string name) => name.ToLowerInvariant() switch
    {
        "weak" => Weak,
        "average" => Average,
        "strong" => Strong,
        _ => null
    };
}
