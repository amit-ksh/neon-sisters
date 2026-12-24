namespace NeonSisters.Gameplay;

/// <summary>Attack numbers of one sister (docs/GDD.md section 6).</summary>
public sealed record SisterStats
{
    public static readonly SisterStats Tansy = new()
    {
        Id = SisterId.Tansy,
        AttackSeconds = 1.0 / 8.0,
        ImpactDelaySeconds = 0,
        Damage = 1f,
        Reach = 0.60f,
        ArmouredShare = 0.25f,
        ArmourStrip = 0f,
        KnuckleDamage = 7f,
        RangeMatters = false
    };

    public static readonly SisterStats Oda = new()
    {
        Id = SisterId.Oda,
        AttackSeconds = 0.80,
        ImpactDelaySeconds = 0.10,
        Damage = 5f,
        Reach = 1.3f,
        ArmouredShare = 0.5f,
        ArmourStrip = 3f,
        KnuckleDamage = 11f,
        RangeMatters = true
    };

    public required SisterId Id { get; init; }

    /// <summary>Seconds between two shots or swings while the attack is held.</summary>
    public required double AttackSeconds { get; init; }

    /// <summary>From the start of an attack until it lands.</summary>
    public required double ImpactDelaySeconds { get; init; }
    public required float Damage { get; init; }

    /// <summary>Added to an enemy's radius when aiming: help for Tansy, the size of the ring for Oda.</summary>
    public required float Reach { get; init; }

    /// <summary>Share of the damage that gets through armour.</summary>
    public required float ArmouredShare { get; init; }

    /// <summary>Armour that one attack takes off.</summary>
    public required float ArmourStrip { get; init; }

    /// <summary>What she must do to the glowing knuckle of the boss to cancel a slam: about eight rivets, or two swings.</summary>
    public required float KnuckleDamage { get; init; }

    /// <summary>Close hits do more, far ones less, and close kills pay a bonus.</summary>
    public required bool RangeMatters { get; init; }

    public static SisterStats For(SisterId id) => id == SisterId.Tansy ? Tansy : Oda;
}
