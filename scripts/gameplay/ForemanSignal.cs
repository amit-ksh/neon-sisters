namespace NeonSisters.Gameplay;

/// <summary>What the boss does in one simulation step.</summary>
internal enum ForemanSignal
{
    None,
    Announced,
    Slammed,
    /// <summary>One lump of slag leaves the furnace.</summary>
    Threw
}
