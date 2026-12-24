using System;

namespace NeonSisters.Fx;

/// <summary>
/// Decides between the two quality tiers (docs/ART_STYLE.md section 2). It starts high unless the graphics are part of
/// the processor, and goes down once when the picture stays too slow. It never goes up again: a picture that changes
/// back and forth is worse than a plain one.
/// </summary>
public sealed class QualityGovernor
{
    public const double SlowestAverage = 55;
    public const double PatienceSeconds = 3;

    /// <summary>Loading and the first shaders do not count.</summary>
    public const double WarmUpSeconds = 5;

    /// <summary>A slow screen shows fewer pictures than the graphics could paint. This share of its rate is enough.</summary>
    public const double ShareOfScreen = 0.92;

    /// <summary>One frame never counts for more than this: a single hitch is not a slow picture.</summary>
    private const double LongestFrame = 0.1;

    private readonly bool _isForced;
    private readonly double _limit;
    private double _warmUp = WarmUpSeconds;
    private double _seconds;
    private int _frames;

    /// <param name="wish">"high", "low" or null to decide by itself.</param>
    /// <param name="isIntegrated">The graphics share the processor's memory.</param>
    /// <param name="screenRate">Pictures a second the screen can show, or 0 when it is not known.</param>
    public QualityGovernor(string? wish, bool isIntegrated, double screenRate = 0)
    {
        _limit = screenRate > 0 ? Math.Min(SlowestAverage, ShareOfScreen * screenRate) : SlowestAverage;
        _isForced = wish is not null && (Is(wish, "high") || Is(wish, "low"));
        IsHigh = _isForced ? Is(wish!, "high") : !isIntegrated;
    }

    public bool IsHigh { get; private set; }

    /// <summary>Call it once per drawn frame. Returns true when the tier has just changed.</summary>
    public bool Step(double deltaSeconds)
    {
        if (_isForced || !IsHigh)
        {
            return false;
        }

        if (_warmUp > 0)
        {
            _warmUp -= deltaSeconds;
            return false;
        }

        _seconds += Math.Min(deltaSeconds, LongestFrame);
        _frames++;
        if (_seconds < PatienceSeconds)
        {
            return false;
        }

        IsHigh = _frames / _seconds >= _limit;
        _seconds = 0;
        _frames = 0;
        return !IsHigh;
    }

    /// <summary>The window was hidden or the machine slept: what was measured says nothing.</summary>
    public void Forget()
    {
        _seconds = 0;
        _frames = 0;
    }

    private static bool Is(string wish, string tier) => wish.Equals(tier, StringComparison.OrdinalIgnoreCase);
}
