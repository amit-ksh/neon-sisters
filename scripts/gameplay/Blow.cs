namespace NeonSisters.Gameplay;

/// <summary>One hit on an enemy, whatever caused it.</summary>
/// <param name="Damage">Before armour.</param>
/// <param name="ArmouredShare">Share of the damage that gets through while armour is left.</param>
/// <param name="ArmourStrip">Armour it takes off.</param>
/// <param name="StunSeconds">How long a survivor stands still, 0 for not at all.</param>
public readonly record struct Blow(float Damage, float ArmouredShare = 1f, float ArmourStrip = 0f, double StunSeconds = 0);
