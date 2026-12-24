namespace NeonSisters.Gameplay;

/// <summary>Every rule number of docs/GDD.md that does not belong to one sister or one enemy.</summary>
public static class Tuning
{
    public const double StepSeconds = 1.0 / 60.0;

    public const int MaximumPips = 5;
    public const double InvulnerableSeconds = 0.9;

    /// <summary>Until then the last pip cannot be lost, so every visitor sees the boss.</summary>
    public const double SafetyNetSeconds = 60.0;
    public const double ComboSeconds = 4.0;

    /// <summary>A press this shortly before the weapon is ready still counts.</summary>
    public const double AttackBufferSeconds = 0.25;

    /// <summary>Where runners stop, in metres in front of the camera.</summary>
    public const float FrontLine = 6f;
    public const float CloseRange = 11f;
    public const float FarRange = 20f;
    public const float CloseDamage = 2f;
    public const float FarDamage = 0.5f;
    public const double CloseScoreBonus = 1.5;

    public const double PlaySeconds = 95.0;
    public const int EndBonusPerPip = 500;
    public const int EndBonusPerSecond = 100;

    public const int MaximumEnemies = 24;
    public const int MaximumTelegraphs = 2;
}
