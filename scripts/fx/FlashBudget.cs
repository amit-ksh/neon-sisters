using System;

namespace NeonSisters.Fx;

/// <summary>
/// Counts what lights up a good part of the picture, so that it never does more than three times in a second
/// (docs/ART_STYLE.md section 6). Two of them are for effects; one is left for what moves and for the machines.
/// </summary>
public sealed class FlashBudget
{
    public const int PerSecond = 2;

    /// <summary>What starts this close together is one flash.</summary>
    public const double TogetherSeconds = 0.1;

    private readonly double[] _starts = new double[4];
    private double _now;
    private int _next;

    public FlashBudget() => Clear();

    public void Step(double deltaSeconds) => _now += deltaSeconds;

    public void Clear() => Array.Fill(_starts, double.NegativeInfinity);

    /// <summary>Asks for a flash. False: there were enough, show it small.</summary>
    /// <param name="after">Seconds until it starts.</param>
    public bool Take(double after = 0)
    {
        var start = _now + after;
        var others = 0;
        foreach (var other in _starts)
        {
            if (Math.Abs(start - other) <= TogetherSeconds)
            {
                return true;
            }

            others += Math.Abs(start - other) < 1 ? 1 : 0;
        }

        if (others >= PerSecond)
        {
            return false;
        }

        Note(start);
        return true;
    }

    /// <summary>For the rare things that are always shown: what comes after them has to be quiet.</summary>
    public void Spend() => Note(_now);

    private void Note(double start)
    {
        _starts[_next] = start;
        _next = (_next + 1) % _starts.Length;
    }
}
