using System;

namespace NeonSisters.Gameplay;

/// <summary>The player's health in pips, and the short safety after a hit (docs/GDD.md section 5).</summary>
public sealed class Vitals
{
    private double _invulnerableFor;

    public int Pips { get; private set; } = Tuning.MaximumPips;
    public bool IsDown => Pips <= 0;
    public bool IsInvulnerable => _invulnerableFor > 0;

    /// <summary>Time since the last hit that got through, or since the start.</summary>
    public double SecondsUnhurt { get; private set; }

    public void Step(double deltaSeconds)
    {
        _invulnerableFor = Math.Max(0, _invulnerableFor - deltaSeconds);
        SecondsUnhurt += deltaSeconds;
    }

    /// <summary>
    /// Takes a hit. Returns the pips lost, 0 when the safety net kept the last one, or null when nothing can hurt now.
    /// </summary>
    public int? Hurt(int pips, bool keepsLastPip)
    {
        if (IsInvulnerable || IsDown)
        {
            return null;
        }

        var lost = Math.Min(pips, keepsLastPip ? Pips - 1 : Pips);
        Pips -= lost;
        _invulnerableFor = Tuning.InvulnerableSeconds;
        SecondsUnhurt = 0;
        return lost;
    }

    /// <summary>Returns true when there was something to heal.</summary>
    public bool Heal(int pips)
    {
        var before = Pips;
        Pips = IsDown ? 0 : Math.Min(Tuning.MaximumPips, Pips + pips);
        return Pips > before;
    }
}
