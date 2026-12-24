namespace NeonSisters.Gameplay;

/// <summary>Where a hit lands on the boss. A swing that reaches several of them counts for the first in this order.</summary>
public enum ForemanPart
{
    /// <summary>Glows while he announces a slam.</summary>
    Knuckle,
    /// <summary>Open from his second shift on.</summary>
    Door,
    Face,
    Body
}
