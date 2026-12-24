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

    public const int GuardCharges = 3;

    /// <summary>After the last block, and then between two charges.</summary>
    public const double GuardReturnSeconds = 2.0;

    /// <summary>A hit this soon after the palm opened is guarded perfectly.</summary>
    public const double PerfectGuardSeconds = 0.40;
    public const int PerfectGuardPoints = 150;
    public const float PerfectGuardCharge = 8f;

    /// <summary>A press this shortly before the weapon is ready still counts.</summary>
    public const double AttackBufferSeconds = 0.25;

    /// <summary>Where runners stop, in metres in front of the camera.</summary>
    public const float FrontLine = 6f;
    public const float CloseRange = 11f;
    public const float FarRange = 20f;
    public const float CloseDamage = 2f;
    public const float FarDamage = 0.5f;
    public const double CloseScoreBonus = 1.5;

    /// <summary>Every tenth shot is a jam jar.</summary>
    public const int JarEvery = 10;
    public const float JarReach = 2.2f;

    /// <summary>Every fourth swing in a row is a great toll.</summary>
    public const int GreatTollEvery = 4;
    public const float GreatTollReach = 2.6f;
    public const double GreatTollStunSeconds = 1.0;

    /// <summary>Two swings with at most this much time between their starts are "in a row".</summary>
    public const double SwingChainSeconds = 1.2;

    public const int PartyJars = 6;
    public const float BigTollPushMetres = 6f;
    public const double UltimateSeconds = 5.0;
    public const double RocketSeconds = 0.10;

    /// <summary>How fast time runs for enemies and their shots during Midnight.</summary>
    public const double MidnightSpeed = 0.35;

    /// <summary>So often a swing hits the Foreman during Midnight.</summary>
    public const int MidnightHits = 3;

    /// <summary>From then on nobody is without an ultimate.</summary>
    public const double FinaleSeconds = 80.0;

    public const double SlagFlightSeconds = 1.4;
    public const float SlagRadius = 0.25f;
    public const int SlagPoints = 100;
    public const float SlagCharge = 2f;

    public const double PlaySeconds = 95.0;
    public const int EndBonusPerPip = 500;
    public const int EndBonusPerSecond = 100;

    public const int MaximumEnemies = 24;
    public const int MaximumProjectiles = 12;

    /// <summary>Health that every rail move gives back.</summary>
    public const int RailPips = 1;
}
