using System;

namespace NeonSisters.Gameplay;

/// <summary>Numbers of one enemy kind (docs/GDD.md section 7).</summary>
public sealed record EnemyStats
{
    public static readonly EnemyStats Clatterpail = new()
    {
        Kind = EnemyKind.Clatterpail,
        Health = 2f,
        Speed = 5f,
        Radius = 0.35f,
        CentreHeight = 0.45f,
        TelegraphSeconds = 1.0,
        RecoverSeconds = 1.6,
        AttackPips = 1,
        Points = 100,
        ClapperCharge = 4f,
        WeaveMetres = 0.8f,
        HopMetres = 0.4f,
        StrideMetres = 2.2f
    };

    public static readonly EnemyStats Lamplugger = new()
    {
        Kind = EnemyKind.Lamplugger,
        Health = 3f,
        Speed = 6f,
        Radius = 0.40f,
        CentreHeight = 2.6f,
        HoverMetres = 1.6f,
        EntryMetres = 8f,
        Attack = EnemyAttack.Lob,
        TelegraphSeconds = 1.0,
        RecoverSeconds = 2.0,
        AttackPips = 1,
        Points = 150,
        ClapperCharge = 6f,
        WeaveMetres = 0.5f
    };

    public static readonly EnemyStats Carboy = new()
    {
        Kind = EnemyKind.Carboy,
        Health = 1f,
        Speed = 4f,
        Radius = 0.45f,
        CentreHeight = 0.70f,
        Attack = EnemyAttack.Burst,
        TelegraphSeconds = 1.0,
        RecoverSeconds = 0,
        AttackPips = 1,
        Points = 200,
        ClapperCharge = 6f,
        BlastDamage = 6f,
        BlastReach = 3.5f,
        WeaveMetres = 0.3f,
        StrideMetres = 0.5f
    };

    public static readonly EnemyStats Boilerback = new()
    {
        Kind = EnemyKind.Boilerback,
        Health = 10f,
        Armour = 6f,
        Speed = 1.8f,
        Radius = 0.90f,
        CentreHeight = 1.10f,
        TelegraphSeconds = 1.4,
        RecoverSeconds = 2.4,
        AttackPips = 2,
        Points = 400,
        ClapperCharge = 14f,
        HopMetres = 0.08f,
        StrideMetres = 0.9f
    };

    public required EnemyKind Kind { get; init; }
    public required float Health { get; init; }
    public float Armour { get; init; }

    /// <summary>Metres per second toward the player.</summary>
    public required float Speed { get; init; }
    public required float Radius { get; init; }

    /// <summary>Height of the centre while standing. A floating enemy hovers up to <see cref="HoverMetres"/> higher.</summary>
    public required float CentreHeight { get; init; }
    public float HoverMetres { get; init; }

    /// <summary>How far behind its spot a floating enemy appears.</summary>
    public float EntryMetres { get; init; }

    /// <summary>Runs to the front line. The others float to a spot of their own.</summary>
    public bool IsRunner => HoverMetres <= 0;
    public EnemyAttack Attack { get; init; } = EnemyAttack.Strike;
    public required double TelegraphSeconds { get; init; }

    /// <summary>From the first sign until the attack reaches the sister.</summary>
    public double SecondsToImpact => TelegraphSeconds + (Attack == EnemyAttack.Lob ? Tuning.SlagFlightSeconds : 0);

    /// <summary>Rest after an attack.</summary>
    public required double RecoverSeconds { get; init; }
    public required int AttackPips { get; init; }
    public required int Points { get; init; }

    /// <summary>What a kill adds to the Clapper.</summary>
    public required float ClapperCharge { get; init; }

    /// <summary>What a kill does to the enemies around it.</summary>
    public float BlastDamage { get; init; }
    public float BlastReach { get; init; }

    /// <summary>How far it sways out of its lane when far away. It runs straight at the front line.</summary>
    public float WeaveMetres { get; init; }
    public float HopMetres { get; init; }

    /// <summary>Way of one hop or step.</summary>
    public float StrideMetres { get; init; } = 1f;

    public static EnemyStats For(EnemyKind kind) => kind switch
    {
        EnemyKind.Clatterpail => Clatterpail,
        EnemyKind.Lamplugger => Lamplugger,
        EnemyKind.Carboy => Carboy,
        EnemyKind.Boilerback => Boilerback,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown enemy.")
    };
}
