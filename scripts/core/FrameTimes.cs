using System;

namespace NeonSisters.Core;

/// <summary>Lengths of the frames of a measurement, and what they mean for the player (docs/BUILD_PLAN.md step 15).</summary>
public sealed class FrameTimes
{
    public const double LeastFrames = 60;
    public const double LongestSeconds = 0.020;

    private readonly double[] _seconds;
    private double _sum;

    /// <param name="capacity">What comes after so many frames is left out, so that measuring makes no garbage.</param>
    public FrameTimes(int capacity) => _seconds = new double[capacity];

    public int Count { get; private set; }
    public double Total => _sum;

    /// <summary>More frames do not fit.</summary>
    public bool IsFull => Count == _seconds.Length;
    public double FramesPerSecond => _sum > 0 ? Count / _sum : 0;

    /// <summary>At least 60 frames a second on average, and 99 of 100 frames take at most 20 ms.</summary>
    public bool IsGoodEnough => FramesPerSecond >= LeastFrames && Percentile(0.99) <= LongestSeconds;

    public void Add(double seconds)
    {
        if (Count < _seconds.Length)
        {
            _seconds[Count++] = seconds;
            _sum += seconds;
        }
    }

    /// <param name="share">0.99: this share of the frames was as short or shorter.</param>
    public double Percentile(double share)
    {
        if (Count == 0)
        {
            return 0;
        }

        var sorted = _seconds.AsSpan(0, Count).ToArray();
        Array.Sort(sorted);
        return sorted[Math.Clamp((int)Math.Ceiling(share * Count) - 1, 0, Count - 1)];
    }
}
