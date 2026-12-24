namespace NeonSisters.Fx;

/// <summary>The two flat drawings of the biggest moments: ink on paper, then one flat colour. Rare on purpose.</summary>
public sealed class BigBeat
{
    public const double DrawingSeconds = 0.07;

    /// <summary>From one to the next (docs/ART_STYLE.md section 6).</summary>
    public const double Spacing = 6;

    private double _sinceStart = double.PositiveInfinity;

    /// <summary>0 = the picture as it is, 1 = ink on paper, 2 = one flat colour.</summary>
    public int Drawing => _sinceStart < DrawingSeconds ? 1 : _sinceStart < 2 * DrawingSeconds ? 2 : 0;

    /// <summary>Returns false when the last one was too short a time ago.</summary>
    public bool Start()
    {
        if (_sinceStart < Spacing)
        {
            return false;
        }

        _sinceStart = 0;
        return true;
    }

    /// <summary>Counts real time, also while the fight is held.</summary>
    public void Step(double deltaSeconds) => _sinceStart += deltaSeconds;
}
