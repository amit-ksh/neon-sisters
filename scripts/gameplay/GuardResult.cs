namespace NeonSisters.Gameplay;

/// <summary>What the guard did with an attack.</summary>
public enum GuardResult
{
    /// <summary>The guard was down: the attack hurts.</summary>
    Open,
    Blocked,
    /// <summary>Blocked with the last charge.</summary>
    Broken,
    /// <summary>Raised just in time: costs nothing, pays points and sends shots back.</summary>
    Perfect
}
