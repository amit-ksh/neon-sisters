using System;

namespace NeonSisters.Gameplay;

/// <summary>The power meter (docs/GDD.md section 5). Kills and perfect guards fill it, the victory sign spends it.</summary>
public sealed class Clapper
{
    public const float Full = 100f;
    public const float SpecialCost = 50f;

    /// <summary>0 to 100.</summary>
    public float Charge { get; private set; }

    /// <summary>What the victory sign would do now.</summary>
    public PowerKind Ready => Charge >= Full ? PowerKind.Ultimate : Charge >= SpecialCost ? PowerKind.Special : PowerKind.None;

    /// <summary>Returns the power that became ready through this gain, or None when nothing new did.</summary>
    public PowerKind Add(float gain)
    {
        var before = Ready;
        Charge = Math.Min(Full, Charge + gain);
        return Ready == before ? PowerKind.None : Ready;
    }

    /// <summary>Takes the price of the power that is ready and returns it. Below half nothing happens.</summary>
    public PowerKind Spend()
    {
        var power = Ready;
        Charge -= power switch
        {
            PowerKind.Ultimate => Full,
            PowerKind.Special => SpecialCost,
            _ => 0f
        };
        return power;
    }
}
