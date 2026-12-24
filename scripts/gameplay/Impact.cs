namespace NeonSisters.Gameplay;

/// <summary>How hard an event is felt.</summary>
/// <param name="Trauma">For the shake of the picture, 0 to 1.</param>
/// <param name="HoldSeconds">Hit-stop, 0 for none.</param>
/// <param name="IsBiggest">One of the few moments with full-frame drawings.</param>
public readonly record struct Impact(double Trauma, double HoldSeconds = 0, bool IsBiggest = false)
{
    /// <summary>Most events are only seen and heard.</summary>
    public static Impact Of(BattleEventKind kind, float value) => kind switch
    {
        BattleEventKind.SwingLanded => new Impact(0.16),
        BattleEventKind.JarBurst => new Impact(0.22),
        BattleEventKind.ArmourBroken => new Impact(0.26, 0.04),
        BattleEventKind.CarboyBurst => new Impact(0.34, 0.045),
        BattleEventKind.GreatTollLanded => new Impact(0.4, 0.05),
        BattleEventKind.GuardPerfect => new Impact(0.2, 0.045),
        BattleEventKind.GuardBlocked => new Impact(0.24),
        BattleEventKind.PlayerHurt => new Impact(0.45),
        BattleEventKind.ForemanSlammed => new Impact(0.6),
        BattleEventKind.KnuckleBroken => new Impact(0.5, 0.06),
        BattleEventKind.ForemanShiftStarted => new Impact(0.45),
        BattleEventKind.PowerStarted when (PowerKind)(int)value == PowerKind.Ultimate => new Impact(0.5, 0, true),
        BattleEventKind.PowerStarted => new Impact(0.5),
        BattleEventKind.ForemanDefeated => new Impact(0.9, 0.06, true),
        _ => default
    };
}
