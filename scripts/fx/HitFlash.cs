namespace NeonSisters.Fx;

/// <summary>
/// Says when something that was hit turns white for a moment. Tansy hits eight times a second, and that must not become
/// a flicker: at most three flashes a second (docs/ART_STYLE.md section 6).
/// </summary>
/// <param name="spacing">Seconds from one flash to the next. Something big needs more.</param>
public sealed class HitFlash(double spacing = HitFlash.Spacing)
{
    public const double Seconds = 0.08;
    public const double Spacing = 0.35;

    /// <summary>For the boss, who is hit all the time and fills a good part of the picture. Sparks show every single hit.</summary>
    public const double LargeSpacing = 1.1;

    private double _sinceStart = double.PositiveInfinity;

    /// <summary>Call once per frame.</summary>
    /// <param name="deltaSeconds">Length of the frame.</param>
    /// <param name="secondsSinceHit">Since the last hit.</param>
    public bool Step(double deltaSeconds, double secondsSinceHit)
    {
        _sinceStart += deltaSeconds;
        if (secondsSinceHit < Seconds && _sinceStart >= spacing)
        {
            _sinceStart = 0;
        }

        return _sinceStart < Seconds;
    }

    /// <summary>Somebody new, who was never hit.</summary>
    public void Reset() => _sinceStart = double.PositiveInfinity;
}
