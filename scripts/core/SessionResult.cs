using NeonSisters.Gameplay;

namespace NeonSisters.Core;

/// <summary>What is left of a fight when it is over.</summary>
public readonly record struct SessionResult(
    SisterId Sister, SessionOutcome Outcome, int Score, int BestCombo, int Kills, int HitsTaken, int MostAtOnce)
{
    public static SessionResult Of(Battle battle) => new(
        battle.Sister.Id, battle.Outcome, battle.Score.Score, battle.Score.BestCombo, battle.Score.Kills, battle.HitsTaken, battle.MostAtOnce);
}
