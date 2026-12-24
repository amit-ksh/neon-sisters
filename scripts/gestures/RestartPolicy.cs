using System;

namespace NeonSisters.Gestures;

/// <summary>
/// Keeps the hand tracker process alive (docs/TECH_DESIGN.md section 2): starts it again after growing pauses, without a
/// limit, and stops one that runs but has gone silent.
/// </summary>
public sealed class RestartPolicy
{
    public const double CheckSeconds = 1.0;
    public const double HealthySeconds = 30.0;

    /// <summary>A tracker that sent packets before and then nothing for this long hangs.</summary>
    public const double SilenceSeconds = 5.0;

    /// <summary>A fresh tracker needs time to load before its first packet.</summary>
    public const double LoadingSeconds = 30.0;

    /// <summary>While packets are this fresh, somebody else runs a tracker by hand; do not start a second one.</summary>
    public const double FreshSeconds = 1.0;

    private static readonly double[] Pauses = [1, 3, 10, 30];

    private double _untilCheck = CheckSeconds;
    private double _silentFor = double.PositiveInfinity;
    private double _downFor;
    private double _upFor;
    private int _nextPause;
    private bool _isDown = true;
    private bool _wasStarted;
    private bool _hasSentPackets;

    /// <summary>Tell the policy that a good packet has arrived.</summary>
    public void PacketArrived()
    {
        _silentFor = 0;
        _hasSentPackets = true;
    }

    /// <summary>Call every frame. <paramref name="isRunning"/> is asked once per check only.</summary>
    public RestartAction Update(double deltaSeconds, Func<bool> isRunning)
    {
        _silentFor += deltaSeconds;
        _untilCheck -= deltaSeconds;
        if (_untilCheck > 0)
        {
            return RestartAction.None;
        }

        var elapsed = CheckSeconds - _untilCheck;
        _untilCheck = CheckSeconds;
        return isRunning() ? CheckRunning(elapsed) : CheckStopped(elapsed);
    }

    private RestartAction CheckRunning(double elapsed)
    {
        _isDown = false;
        _upFor += elapsed;
        if (_hasSentPackets ? _silentFor >= SilenceSeconds : _upFor >= LoadingSeconds)
        {
            return RestartAction.Stop;
        }

        if (_upFor >= HealthySeconds)
        {
            _nextPause = 0;
        }

        return RestartAction.None;
    }

    private RestartAction CheckStopped(double elapsed)
    {
        if (!_isDown)
        {
            // The pause counts from here: nobody knows how long ago in the last second it stopped.
            _isDown = true;
            _downFor = 0;
            return RestartAction.None;
        }

        _downFor += elapsed;
        if (_downFor < Pauses[_nextPause] || _silentFor < FreshSeconds)
        {
            return RestartAction.None;
        }

        // The very first start is no restart: the pauses begin with the first failure.
        _nextPause = _wasStarted ? Math.Min(_nextPause + 1, Pauses.Length - 1) : 0;
        _wasStarted = true;
        _isDown = false;
        _upFor = 0;
        _hasSentPackets = false;
        return RestartAction.Start;
    }
}
