using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>
/// Says when the picture of the victory hand is large: from the first time a power is ready until one is used, and in
/// the finale (docs/BOOTH.md section 3).
/// </summary>
public sealed class PowerHint
{
    private PowerKind _ready = PowerKind.None;
    private bool _wasUsed;

    public bool IsLarge { get; private set; }

    /// <summary>Call once per frame.</summary>
    /// <param name="ready">What the victory sign would do now.</param>
    /// <param name="elapsedSeconds">Of the fight.</param>
    public void Step(PowerKind ready, double elapsedSeconds)
    {
        // The meter never empties by itself, so less than before means that the player has found the sign.
        _wasUsed |= ready < _ready;
        _ready = ready;
        IsLarge = ready != PowerKind.None && (!_wasUsed || elapsedSeconds >= Tuning.FinaleSeconds);
    }

    /// <summary>A new fight.</summary>
    public void Reset()
    {
        _ready = PowerKind.None;
        _wasUsed = IsLarge = false;
    }
}
