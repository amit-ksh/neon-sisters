using System;

namespace NeonSisters.Gameplay;

/// <summary>
/// Turns uneven frame times into a whole number of equal simulation steps. After a long hitch the missing time is
/// dropped instead of caught up, so the fight never runs in fast motion.
/// </summary>
public sealed class FixedStepper
{
    private readonly double _stepSeconds;
    private readonly int _maximumSteps;
    private double _left;

    public FixedStepper(double stepSeconds, int maximumSteps)
    {
        _stepSeconds = stepSeconds;
        _maximumSteps = maximumSteps;
    }

    /// <summary>0 to 1: how far the picture is on its way from the last step to the next.</summary>
    public float Blend => (float)(_left / _stepSeconds);

    /// <summary>Adds a frame and returns how many steps to run now.</summary>
    public int Advance(double deltaSeconds)
    {
        _left += Math.Max(0, deltaSeconds);
        var steps = (int)(_left / _stepSeconds);
        if (steps > _maximumSteps)
        {
            _left = 0;
            return _maximumSteps;
        }

        _left -= steps * _stepSeconds;
        return steps;
    }

    public void Reset() => _left = 0;
}
