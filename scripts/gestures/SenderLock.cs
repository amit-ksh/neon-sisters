namespace NeonSisters.Gestures;

/// <summary>
/// Listens to one tracker at a time. When two of them send (one was started by hand), their clocks differ,
/// and mixing them would tear every timer behind them apart.
/// </summary>
public sealed class SenderLock
{
    /// <summary>After this long without a packet from the current tracker another one may take over.</summary>
    public const double SilenceSeconds = 1.0;

    private int _port;
    private double _silentFor = double.PositiveInfinity;

    /// <summary>Call for every good packet. False means: it comes from a second tracker, ignore it.</summary>
    public bool Accepts(int port)
    {
        if (port != _port && _silentFor < SilenceSeconds)
        {
            return false;
        }

        _port = port;
        _silentFor = 0;
        return true;
    }

    /// <summary>Call once per frame.</summary>
    public void Update(double deltaSeconds) => _silentFor += deltaSeconds;
}
