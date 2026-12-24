namespace NeonSisters.Audio;

/// <summary>When a sister says something. Three lines each (docs/AUDIO.md section 4).</summary>
public enum BarkKind
{
    /// <summary>The player points at her on the select screen.</summary>
    Select,
    /// <summary>The fight begins.</summary>
    Start,
    /// <summary>The multiplier goes up.</summary>
    Shoot,
    Hit,
    Special,
    Ultimate,
    /// <summary>One heart is left.</summary>
    LowHp,
    Win,
    Lose,
    /// <summary>Nobody does anything.</summary>
    Idle
}
