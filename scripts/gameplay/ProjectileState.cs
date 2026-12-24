namespace NeonSisters.Gameplay;

public enum ProjectileState
{
    /// <summary>Free slot in the pool.</summary>
    Inactive,
    /// <summary>Flies at the sister.</summary>
    Incoming,
    /// <summary>A perfect guard sent it back to the enemy that threw it.</summary>
    Returning
}
