using System;

namespace NeonSisters.Gameplay;

/// <summary>
/// The palm shield (docs/GDD.md section 5). Holding it costs nothing, because an open palm is also how people rest.
/// Only blocked attacks use up charges.
/// </summary>
public sealed class Guard
{
    private const double Epsilon = 1e-9;

    private bool _isPalmOpen;
    private double _palmOpenFor;
    private double _untilReturn;

    public int Charges { get; private set; } = Tuning.GuardCharges;
    public bool IsUp => _isPalmOpen && !IsBroken;

    /// <summary>No charge left: the guard stays down until the first one is back.</summary>
    public bool IsBroken => Charges == 0;

    /// <summary>0 to 1: the way to the next charge. 1 when none is missing.</summary>
    public double ReturnProgress => Charges == Tuning.GuardCharges ? 1 : Math.Clamp(1 - _untilReturn / Tuning.GuardReturnSeconds, 0, 1);

    /// <summary>Returns true when a charge came back in this step.</summary>
    public bool Step(double deltaSeconds, bool isPalmOpen)
    {
        _palmOpenFor = isPalmOpen && _isPalmOpen ? _palmOpenFor + deltaSeconds : 0;
        _isPalmOpen = isPalmOpen;
        if (Charges == Tuning.GuardCharges)
        {
            return false;
        }

        _untilReturn -= deltaSeconds;
        if (_untilReturn > Epsilon)
        {
            return false;
        }

        Charges++;
        _untilReturn += Tuning.GuardReturnSeconds;
        return true;
    }

    /// <summary>An attack arrives. <paramref name="cost"/> is 1 for a light and 2 for a heavy one.</summary>
    public GuardResult Take(int cost)
    {
        if (!IsUp)
        {
            return GuardResult.Open;
        }

        if (_palmOpenFor <= Tuning.PerfectGuardSeconds + Epsilon)
        {
            return GuardResult.Perfect;
        }

        Charges = Math.Max(0, Charges - cost);
        _untilReturn = Tuning.GuardReturnSeconds;
        return IsBroken ? GuardResult.Broken : GuardResult.Blocked;
    }
}
