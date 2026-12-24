namespace NeonSisters.Gameplay;

public enum BattleEventKind
{
    /// <summary>A rivet left the kettle. Position = where it ends.</summary>
    ShotFired,
    /// <summary>The bell starts to move. Its ring follows after <see cref="SisterStats.ImpactDelaySeconds"/>.</summary>
    SwingStarted,
    /// <summary>The bell's ring of sound. Position = centre, Value = radius.</summary>
    SwingLanded,
    /// <summary>Position = where the body was hit, Value = damage done.</summary>
    EnemyHit,
    EnemyKilled,
    EnemySpawned,
    /// <summary>An enemy announces an attack. Value = seconds until it lands.</summary>
    TelegraphStarted,
    EnemyAttacked,
    /// <summary>Value = pips lost. 0 = the safety net saved the last one.</summary>
    PlayerHurt,
    /// <summary>Value = points, already multiplied.</summary>
    ScoreAwarded,
    /// <summary>Value = the new multiplier.</summary>
    MultiplierChanged,
    /// <summary>Too long without a hit.</summary>
    ComboLost,
    /// <summary>Value = the <see cref="SessionOutcome"/> as a number.</summary>
    SessionEnded
}
