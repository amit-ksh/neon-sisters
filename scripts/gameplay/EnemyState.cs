namespace NeonSisters.Gameplay;

public enum EnemyState
{
    /// <summary>Free slot in the pool.</summary>
    Inactive,
    Approach,
    /// <summary>In position, waiting for its turn to attack.</summary>
    Ready,
    /// <summary>Announces an attack.</summary>
    Telegraph,
    Recover
}
