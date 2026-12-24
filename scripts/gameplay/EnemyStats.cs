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

    public required EnemyKind Kind { get; init; }
    public required float Health { get; init; }
    public float Armour { get; init; }

    /// <summary>Metres per second toward the player.</summary>
    public required float Speed { get; init; }
    public required float Radius { get; init; }

    /// <summary>Height of the centre while standing.</summary>
    public required float CentreHeight { get; init; }
    public required double TelegraphSeconds { get; init; }

    /// <summary>Rest after an attack.</summary>
    public required double RecoverSeconds { get; init; }
    public required int AttackPips { get; init; }
    public required int Points { get; init; }

    /// <summary>What a kill adds to the Clapper.</summary>
    public required float ClapperCharge { get; init; }

    /// <summary>How far it sways out of its lane when far away. It runs straight at the front line.</summary>
    public float WeaveMetres { get; init; }
    public float HopMetres { get; init; }

    /// <summary>Way of one hop or step.</summary>
    public float StrideMetres { get; init; } = 1f;

    public static EnemyStats For(EnemyKind kind) => kind switch
    {
        EnemyKind.Clatterpail => Clatterpail,
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown enemy.")
    };
}
