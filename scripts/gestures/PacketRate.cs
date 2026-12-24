namespace NeonSisters.Gestures;

/// <summary>Counts packets per second and notices a slow camera, which usually means too little light.</summary>
public sealed class PacketRate
{
    public const int LowPerSecond = 12;
    public const double LowSeconds = 3.0;

    private const double WindowSeconds = 1.0;

    private double _elapsed;
    private double _lowFor;
    private int _count;

    public int PerSecond { get; private set; }

    /// <summary>True after a few slow seconds in a row. A tracker that sends nothing at all is not slow, it is gone.</summary>
    public bool IsLow => _lowFor >= LowSeconds;

    public void Add() => _count++;

    public void Update(double deltaSeconds)
    {
        _elapsed += deltaSeconds;
        if (_elapsed < WindowSeconds)
        {
            return;
        }

        PerSecond = (int)(_count / _elapsed + 0.5);
        _lowFor = PerSecond is > 0 and < LowPerSecond ? _lowFor + _elapsed : 0;
        _elapsed = 0;
        _count = 0;
    }
}
