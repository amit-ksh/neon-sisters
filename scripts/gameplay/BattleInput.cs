namespace NeonSisters.Gameplay;

/// <summary>What the player does during one simulation step.</summary>
public readonly record struct BattleInput(AimRay Aim, bool AttackHeld, bool GuardHeld, bool SpecialPressed);
