using System;

namespace NeonSisters.Gameplay;

/// <summary>Points, combo and multiplier (docs/GDD.md section 10).</summary>
public sealed class ScoreKeeper
{
    private static readonly int[] TierStarts = [0, 5, 12, 22, 35];

    private double _sinceHit;

    public int Score { get; private set; }
    public int Combo { get; private set; }
    public int BestCombo { get; private set; }
    public int Kills { get; private set; }
    public int Multiplier => TierOf(Combo) + 1;

    /// <summary>1 right after a hit, 0 when the combo is about to end.</summary>
    public double ComboTimeLeft => Combo == 0 ? 0 : Math.Clamp(1 - _sinceHit / Tuning.ComboSeconds, 0, 1);

    /// <summary>Returns true when the combo ran out in this step.</summary>
    public bool Step(double deltaSeconds)
    {
        _sinceHit += deltaSeconds;
        if (Combo == 0 || _sinceHit < Tuning.ComboSeconds)
        {
            return false;
        }

        LoseCombo();
        return true;
    }

    /// <summary>A hit that did damage keeps the combo alive without raising it.</summary>
    public void KeepAlive() => _sinceHit = 0;

    /// <summary>Raises the combo by one, then pays with the multiplier it has now. Returns the points paid.</summary>
    public int AwardCombo(int basePoints, double bonus = 1)
    {
        Combo++;
        BestCombo = Math.Max(BestCombo, Combo);
        _sinceHit = 0;
        return Award(basePoints, bonus);
    }

    /// <summary>Pays with the multiplier but does not touch the combo: perfect guards. Returns the points paid.</summary>
    public int Award(int basePoints, double bonus = 1)
    {
        var points = (int)Math.Round(basePoints * bonus * Multiplier);
        Score += points;
        return points;
    }

    /// <summary>Points that no multiplier touches: the bonuses at the end.</summary>
    public void AwardFlat(int points) => Score += points;

    public void CountKill() => Kills++;

    /// <summary>Lost health drops the combo to the start of the tier below.</summary>
    public void Punish() => Combo = TierStarts[Math.Max(0, TierOf(Combo) - 1)];

    public void LoseCombo() => Combo = 0;

    private static int TierOf(int combo)
    {
        var tier = 0;
        while (tier + 1 < TierStarts.Length && combo >= TierStarts[tier + 1])
        {
            tier++;
        }

        return tier;
    }
}
