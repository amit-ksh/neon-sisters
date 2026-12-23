using System;

namespace NeonSisters.Gestures;

/// <summary>
/// One Euro filter (Casiez et al., 2012): heavy smoothing when the hand is still (no jitter),
/// light smoothing when it moves fast (low lag).
/// </summary>
public sealed class OneEuroFilter
{
    private bool _initialised;
    private double _value;
    private double _derivative;
    private double _lastTimestamp;

    public OneEuroFilter(double minCutoffHz = 1.0, double beta = 0.0, double derivativeCutoffHz = 1.0)
    {
        if (!(minCutoffHz > 0) || double.IsInfinity(minCutoffHz))
        {
            throw new ArgumentOutOfRangeException(nameof(minCutoffHz), "Must be positive and finite.");
        }

        if (!(beta >= 0) || double.IsInfinity(beta))
        {
            throw new ArgumentOutOfRangeException(nameof(beta), "Must be zero or positive and finite.");
        }

        if (!(derivativeCutoffHz > 0) || double.IsInfinity(derivativeCutoffHz))
        {
            throw new ArgumentOutOfRangeException(nameof(derivativeCutoffHz), "Must be positive and finite.");
        }

        MinCutoffHz = minCutoffHz;
        Beta = beta;
        DerivativeCutoffHz = derivativeCutoffHz;
    }

    public double MinCutoffHz { get; }
    public double Beta { get; }
    public double DerivativeCutoffHz { get; }

    /// <summary>Filters one sample. Samples with a timestamp that is not newer than the last one return the last output.</summary>
    public double Filter(double value, double timestampSeconds)
    {
        if (!_initialised)
        {
            _initialised = true;
            _value = value;
            _derivative = 0;
            _lastTimestamp = timestampSeconds;
            return value;
        }

        var deltaTime = timestampSeconds - _lastTimestamp;
        if (!(deltaTime > 0))
        {
            return _value;
        }

        _lastTimestamp = timestampSeconds;
        var rawDerivative = (value - _value) / deltaTime;
        _derivative += Alpha(DerivativeCutoffHz, deltaTime) * (rawDerivative - _derivative);
        var cutoff = MinCutoffHz + Beta * Math.Abs(_derivative);
        _value += Alpha(cutoff, deltaTime) * (value - _value);
        return _value;
    }

    public void Reset() => _initialised = false;

    private static double Alpha(double cutoffHz, double deltaTime)
    {
        var tau = 1.0 / (2.0 * Math.PI * cutoffHz);
        return 1.0 / (1.0 + tau / deltaTime);
    }
}
