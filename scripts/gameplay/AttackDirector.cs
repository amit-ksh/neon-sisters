namespace NeonSisters.Gameplay;

/// <summary>
/// Decides when the next enemy may announce an attack (docs/GDD.md sections 7 and 11), so the fight is never unfair and
/// never asleep. It counts in enemy time, which runs slower during Midnight.
/// </summary>
internal sealed class AttackDirector
{
    /// <summary>Two hits never land closer together than this.</summary>
    public const double LandingSpacing = 0.6;
    public const int MaximumTelegraphs = 2;

    /// <summary>At this much health or less the gaps grow.</summary>
    public const int MercyPips = 2;
    public const double MercyFactor = 1.35;

    /// <summary>After this long without damage the gaps shrink.</summary>
    public const double PrideSeconds = 20.0;
    public const double PrideFactor = 0.88;

    private const double Epsilon = 1e-9;

    private double _sinceLastStart = double.PositiveInfinity;

    public void Step(double enemySeconds) => _sinceLastStart += enemySeconds;

    /// <param name="gap">The gap that holds now, or null while nobody may attack.</param>
    /// <param name="telegraphs">How many enemies announce an attack at this moment.</param>
    public bool MayStart(double? gap, int telegraphs) =>
        gap is { } seconds && telegraphs < MaximumTelegraphs && _sinceLastStart >= seconds - Epsilon;

    /// <summary>An enemy has just announced an attack.</summary>
    public void CountStart() => _sinceLastStart = 0;

    /// <summary>Mercy for a player in trouble, pride for one who is never hit.</summary>
    public static double? Adjust(double? gap, int pips, double secondsUnhurt) =>
        gap * (pips <= MercyPips ? MercyFactor : 1) * (secondsUnhurt >= PrideSeconds ? PrideFactor : 1);
}
