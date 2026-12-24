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
    Recover,
    /// <summary>Stands still after a great toll. What it was about to do is forgotten.</summary>
    Stunned,
    /// <summary>Slides back after the Big Toll.</summary>
    ThrownBack,
    /// <summary>The beat is over: runs away, cannot be hit and gives no points.</summary>
    Retreat
}
