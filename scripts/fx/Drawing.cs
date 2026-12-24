namespace NeonSisters.Fx;

/// <summary>One effect on the sheet fx_atlas.png (8 by 8 cells, painted by tools/art/effects.py): which cells, and how fast.</summary>
public readonly record struct Drawing(int First, int Count, double PerSecond, bool IsEndless = false)
{
    /// <summary>Cells next to each other on the sheet.</summary>
    public const int Columns = 8;

    public static readonly Drawing Spark = new(0, 4, 16);
    public static readonly Drawing Splat = new(4, 4, 12);
    public static readonly Drawing Burst = new(8, 8, 16);
    public static readonly Drawing Smoke = new(16, 8, 12);
    public static readonly Drawing Ring = new(24, 8, 20);
    public static readonly Drawing Splash = new(32, 8, 14);
    public static readonly Drawing Firework = new(40, 8, 12);
    public static readonly Drawing Danger = new(48, 4, 6, true);
    public static readonly Drawing Arc = new(52, 4, 8, true);
    public static readonly Drawing Streak = new(56, 4, 24, true);
    public static readonly Drawing Slag = new(60, 4, DrawingClock.PerSecond, true);

    public double Seconds => IsEndless ? double.PositiveInfinity : Count / PerSecond;

    /// <summary>The cell to show after some seconds.</summary>
    public int CellAt(double seconds)
    {
        var number = (int)(seconds * PerSecond);
        return First + (IsEndless ? number % Count : number < Count ? number : Count - 1);
    }
}
