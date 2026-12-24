namespace NeonSisters.Gestures;

/// <summary>
/// Turns sidecar timestamps into a clock that never runs backwards. A sidecar restart or a looping replay
/// starts again at 0, which would freeze every time-based filter behind it.
/// </summary>
public sealed class PacketClock
{
    private const double FallbackStepSeconds = 1.0 / 30.0;
    private const double MaximumStepSeconds = 1.0;

    private bool _started;
    private long _lastTimestampMs;

    public double Seconds { get; private set; }

    public double Advance(long timestampMs)
    {
        if (!_started)
        {
            _started = true;
            _lastTimestampMs = timestampMs;
            return Seconds;
        }

        var step = (timestampMs - _lastTimestampMs) / 1000.0;
        _lastTimestampMs = timestampMs;
        if (step <= 0)
        {
            step = FallbackStepSeconds;
        }
        else if (step > MaximumStepSeconds)
        {
            step = MaximumStepSeconds;
        }

        Seconds += step;
        return Seconds;
    }
}
