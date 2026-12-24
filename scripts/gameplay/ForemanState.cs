namespace NeonSisters.Gameplay;

/// <summary>What the boss is doing.</summary>
public enum ForemanState
{
    /// <summary>His beat has not begun.</summary>
    Away,
    /// <summary>Comes through the gate. Nothing can hurt him yet.</summary>
    Arriving,
    /// <summary>Between two attacks.</summary>
    Resting,
    /// <summary>Announces a slam or a volley.</summary>
    Announcing,
    /// <summary>Throws the lumps of a volley, until the last one has come down.</summary>
    Throwing,
    /// <summary>His knuckle broke: leans in and cannot move.</summary>
    Stunned,
    Down
}
