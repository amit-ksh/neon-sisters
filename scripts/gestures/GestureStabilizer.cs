namespace NeonSisters.Gestures;

/// <summary>
/// Debounces the shape of the hand (docs/GESTURES.md section 3). A new shape takes over after a short time and at least
/// two packets; losing a shape takes longer than gaining one, so a single bad packet never drops an action.
/// Shapes the game does not use count as <see cref="GestureKind.None"/> ("aim only").
/// </summary>
public sealed class GestureStabilizer
{
    public const double FistOnSeconds = 0.050;
    public const double FistOffSeconds = 0.120;
    public const double PalmOnSeconds = 0.060;
    public const double PalmOffSeconds = 0.150;
    public const double VictoryOnSeconds = 0.060;
    public const double VictoryOffSeconds = 0.120;

    private const int MinimumPackets = 2;
    private const double TimeTolerance = 1e-6;

    private bool _isFirstUpdate = true;
    private GestureKind _candidate;
    private double _candidateSince;
    private int _candidatePackets;
    private int _packetsWithoutStable;

    public GestureKind Stable { get; private set; } = GestureKind.None;

    /// <summary>When the stable shape was first shown, which is a little before it became stable.</summary>
    public double StableSince { get; private set; }

    /// <summary>When the stable shape was last really shown. Older than now while the debounce covers a flicker.</summary>
    public double StableSeenAt { get; private set; }

    public GestureKind Update(GestureKind shape, double seconds)
    {
        var kind = HandGeometry.IsUsed(shape) ? shape : GestureKind.None;
        if (_isFirstUpdate)
        {
            _isFirstUpdate = false;
            StableSince = seconds;
            StableSeenAt = seconds;
        }

        if (kind == Stable)
        {
            StableSeenAt = seconds;
            _packetsWithoutStable = 0;
            _candidatePackets = 0;
            return Stable;
        }

        _packetsWithoutStable++;
        if (kind == GestureKind.None)
        {
            _candidatePackets = 0;
        }
        else if (IsConfirmed(kind, seconds))
        {
            Switch(kind, _candidateSince, seconds);
            return Stable;
        }

        // Counted from the last packet that showed the stable shape, so other flickering shapes cannot keep it alive.
        if (Stable != GestureKind.None
            && _packetsWithoutStable >= MinimumPackets
            && seconds - StableSeenAt >= OffSeconds(Stable) - TimeTolerance)
        {
            Switch(GestureKind.None, seconds, seconds);
        }

        return Stable;
    }

    /// <summary>Forgets the shape and starts all timers again.</summary>
    public void Reset()
    {
        _isFirstUpdate = true;
        Stable = GestureKind.None;
        _candidatePackets = 0;
        _packetsWithoutStable = 0;
    }

    private bool IsConfirmed(GestureKind kind, double seconds)
    {
        if (_candidatePackets == 0 || kind != _candidate)
        {
            _candidate = kind;
            _candidateSince = seconds;
            _candidatePackets = 1;
            return false;
        }

        _candidatePackets++;
        return _candidatePackets >= MinimumPackets && seconds - _candidateSince >= OnSeconds(kind) - TimeTolerance;
    }

    private void Switch(GestureKind kind, double since, double seconds)
    {
        Stable = kind;
        StableSince = since;
        StableSeenAt = seconds;
        _packetsWithoutStable = 0;
        if (kind != GestureKind.None)
        {
            _candidatePackets = 0;
        }
    }

    private static double OnSeconds(GestureKind kind) => kind switch
    {
        GestureKind.ClosedFist => FistOnSeconds,
        GestureKind.OpenPalm => PalmOnSeconds,
        _ => VictoryOnSeconds
    };

    private static double OffSeconds(GestureKind kind) => kind switch
    {
        GestureKind.ClosedFist => FistOffSeconds,
        GestureKind.OpenPalm => PalmOffSeconds,
        _ => VictoryOffSeconds
    };
}
