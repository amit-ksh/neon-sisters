namespace NeonSisters.Gameplay;

public enum BattleEventKind
{
    /// <summary>A rivet left the kettle. Position = where it ends.</summary>
    ShotFired,
    /// <summary>Every tenth shot. Position = where it ends, a <see cref="JarBurst"/> follows in the same step.</summary>
    JarFired,
    /// <summary>One jar of the Jar Party flies. Position = its target, Value = seconds until it bursts.</summary>
    JarThrown,
    /// <summary>Value = radius, or 0 for a jar of the Jar Party, which hits only its target.</summary>
    JarBurst,
    /// <summary>A rocket of the fireworks bursts.</summary>
    RocketBurst,
    /// <summary>The bell starts to move; its ring follows after <see cref="SisterStats.ImpactDelaySeconds"/>. Value = radius.</summary>
    SwingStarted,
    /// <summary>The bell's ring of sound. Position = centre, Value = radius.</summary>
    SwingLanded,
    /// <summary>Every fourth swing in a row. Position = centre, Value = radius.</summary>
    GreatTollLanded,
    /// <summary>Position = where the body was hit, Value = damage done.</summary>
    EnemyHit,
    /// <summary>Comes together with <see cref="EnemyHit"/> when there was armour. Value = armour left.</summary>
    ArmourHit,
    ArmourBroken,
    EnemyKilled,
    /// <summary>A carboy goes up. Value = radius.</summary>
    CarboyBurst,
    EnemySpawned,
    /// <summary>The beat is over and it runs away.</summary>
    EnemyRetreated,
    /// <summary>Value = seconds it stands still.</summary>
    EnemyStunned,
    EnemyThrownBack,
    /// <summary>An enemy announces an attack. Value = seconds until it lands.</summary>
    TelegraphStarted,
    /// <summary>A strike or a burst reaches the sister. Value = pips.</summary>
    EnemyAttacked,
    /// <summary>A lump of slag flies at the sister. Value = seconds until it lands.</summary>
    SlagLobbed,
    /// <summary>A lump of slag reaches the sister. Value = pips.</summary>
    SlagLanded,
    SlagShotDown,
    /// <summary>Blown away by the Big Toll, or left behind by a rail move.</summary>
    SlagCleared,
    /// <summary>A perfect guard sent it back.</summary>
    SlagReturned,
    /// <summary>Value = pips lost. 0 = the safety net saved the last one.</summary>
    PlayerHurt,
    /// <summary>Value = charges left.</summary>
    GuardBlocked,
    GuardBroken,
    GuardPerfect,
    /// <summary>A charge is back. Value = charges now.</summary>
    GuardReturned,
    /// <summary>The meter reached the next power. Value = the <see cref="PowerKind"/> as a number.</summary>
    ClapperReady,
    /// <summary>Value = the <see cref="PowerKind"/> as a number.</summary>
    PowerStarted,
    /// <summary>The five seconds of an ultimate are over.</summary>
    PowerEnded,
    /// <summary>The victory sign without enough in the meter.</summary>
    PowerRefused,
    /// <summary>The boss comes through the gate. Value = seconds until he can be hurt.</summary>
    ForemanArrived,
    /// <summary>His second shift opens the furnace door, the third is overtime. Value = 2 or 3.</summary>
    ForemanShiftStarted,
    /// <summary>Position = the knuckle or the door, Value = the <see cref="ForemanAttack"/> as a number.</summary>
    ForemanAnnounced,
    /// <summary>A crane arm reaches the sister. Value = pips.</summary>
    ForemanSlammed,
    /// <summary>Position = where he was hit, Value = damage done.</summary>
    ForemanHit,
    /// <summary>His slam is cancelled. Value = seconds he cannot move.</summary>
    KnuckleBroken,
    ForemanDefeated,
    /// <summary>The Clapper is filled as a present for the last seconds.</summary>
    FinaleStarted,
    /// <summary>Value = 1 to 3.</summary>
    BeatStarted,
    /// <summary>The camera travels on. Value = the beat that is over.</summary>
    RailStarted,
    /// <summary>A rail move gave health back. Value = pips now.</summary>
    PipReturned,
    /// <summary>Value = points, already multiplied.</summary>
    ScoreAwarded,
    /// <summary>Value = the new multiplier.</summary>
    MultiplierChanged,
    /// <summary>Too long without a hit.</summary>
    ComboLost,
    /// <summary>Value = the <see cref="SessionOutcome"/> as a number.</summary>
    SessionEnded
}
