namespace NeonSisters.Fx;

/// <summary>What a sister is doing. A sculpted model has a clip for each (docs/CHARACTERS.md).</summary>
public enum SisterMood
{
    Idle,
    Attack,
    Guard,
    Hurt,
    Special,
    Cheer,
    Defeat,
    Run,
    /// <summary>The player points at her on the select screen.</summary>
    Chosen
}
