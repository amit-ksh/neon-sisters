using NeonSisters.Core;
using NeonSisters.Gameplay;
using Xunit;
using static NeonSisters.Tests.Arena;

namespace NeonSisters.Tests;

public class BragLineTests
{
    [Theory]
    [InlineData(0, 6, 40, 30, "Not a scratch!")]
    [InlineData(1, 6, 40, 30, "6 machines in one blow!")]
    [InlineData(1, 4, 40, 30, "4 machines in one blow!")]
    [InlineData(1, 3, 40, 30, "Longest combo: 40")]
    [InlineData(5, 1, 2, 1, "Longest combo: 2")]
    [InlineData(5, 1, 1, 1, "1 machine scrapped")]
    [InlineData(5, 0, 0, 0, "0 machines scrapped")]
    public void TheBestFactIsTold(int hits, int atOnce, int combo, int kills, string expected) =>
        Assert.Equal(expected, BragLine.Of(new SessionResult(SisterId.Oda, SessionOutcome.TimeUp, 1, combo, kills, hits, atOnce)));

    [Theory]
    [InlineData(1, "1st today")]
    [InlineData(2, "2nd today")]
    [InlineData(3, "3rd today")]
    [InlineData(4, "4th today")]
    [InlineData(11, "11th today")]
    [InlineData(12, "12th today")]
    [InlineData(13, "13th today")]
    [InlineData(21, "21st today")]
    [InlineData(111, "111th today")]
    [InlineData(1002, "1002nd today")]
    public void RanksReadLikeRanks(int rank, string expected) => Assert.Equal(expected, BragLine.Rank(rank));

    [Fact]
    public void TheFightCountsHitsAndTheBestBlow()
    {
        var battle = EmptyStreet(SisterId.Oda);
        Put(battle, 0, 9);
        Put(battle, 0.5f, 9);
        Run(battle, 0.2, () => AimAt(new System.Numerics.Vector3(0, 0.45f, -9)));
        Put(battle, 0, 9);
        Run(battle, 0.9, () => AimAt(new System.Numerics.Vector3(0, 0.45f, -9)));
        Put(battle, 0, Tuning.FrontLine).Enter(EnemyState.Telegraph);
        Run(battle, 1.1, () => Idle);
        var result = SessionResult.Of(battle);
        Assert.Equal((3, 2, 1), (result.Kills, result.MostAtOnce, result.HitsTaken));
    }
}
