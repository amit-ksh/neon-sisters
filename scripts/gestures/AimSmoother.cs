namespace NeonSisters.Gestures;

/// <summary>Smooths a 2D aim point with one <see cref="OneEuroFilter"/> per axis.</summary>
public sealed class AimSmoother
{
    private readonly OneEuroFilter _x;
    private readonly OneEuroFilter _y;

    public AimSmoother(double minCutoffHz, double beta)
    {
        _x = new OneEuroFilter(minCutoffHz, beta);
        _y = new OneEuroFilter(minCutoffHz, beta);
    }

    public (double X, double Y) Update(double x, double y, double timestampSeconds) =>
        (_x.Filter(x, timestampSeconds), _y.Filter(y, timestampSeconds));

    public void Reset()
    {
        _x.Reset();
        _y.Reset();
    }
}
