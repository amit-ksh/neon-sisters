using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>Something that happened in one simulation step, for pictures, sound and logs. EnemySlot is -1 when no enemy is involved.</summary>
public readonly record struct BattleEvent(BattleEventKind Kind, Vector3 Position, float Value, int EnemySlot, EnemyKind EnemyKind);
