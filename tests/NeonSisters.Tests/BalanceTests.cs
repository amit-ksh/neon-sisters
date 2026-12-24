using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NeonSisters.Gameplay;
using Xunit;
using static NeonSisters.Tests.Arena;

namespace NeonSisters.Tests;

/// <summary>The targets of docs/GDD.md section 11, checked with 300 simulated sessions per sister and kind of player.</summary>
public class BalanceTests(BalanceTests.Sessions sessions) : IClassFixture<BalanceTests.Sessions>
{
    public static TheoryData<string, SisterId> Everybody => new()
    {
        { "weak", SisterId.Tansy }, { "weak", SisterId.Oda },
        { "average", SisterId.Tansy }, { "average", SisterId.Oda },
        { "strong", SisterId.Tansy }, { "strong", SisterId.Oda }
    };

    [Theory]
    [InlineData("weak", 0, 25)]
    [InlineData("average", 35, 75)]
    [InlineData("strong", 90, 100)]
    public void PlayersWinAsOftenAsTheyShould(string profile, double least, double most)
    {
        Assert.InRange(WinShare(sessions.Of(profile, SisterId.Tansy)), least, most);
        Assert.InRange(WinShare(sessions.Of(profile, SisterId.Oda)), least, most);
    }

    [Theory]
    [InlineData("weak")]
    [InlineData("average")]
    [InlineData("strong")]
    public void BothSistersScoreAboutTheSame(string profile)
    {
        var tansy = sessions.Of(profile, SisterId.Tansy).Average(end => end.Score);
        var oda = sessions.Of(profile, SisterId.Oda).Average(end => end.Score);
        Assert.InRange(Math.Max(tansy, oda) / Math.Min(tansy, oda), 1, 1.25);
    }

    /// <summary>GDD section 10: what a first-timer and a good player score.</summary>
    [Theory]
    [InlineData("weak", 35_000, 50_000)]
    [InlineData("average", 60_000, 80_000)]
    public void ScoresAreWhatTheBoardIsMadeFor(string profile, int least, int most)
    {
        foreach (var sister in Enum.GetValues<SisterId>())
        {
            var scores = sessions.Of(profile, sister).Select(end => end.Score).Order().ToArray();
            Assert.InRange(scores[scores.Length / 2], least, most);
        }
    }

    [Theory]
    [MemberData(nameof(Everybody))]
    public void NoSessionEndsBeforeSecondSixtyOrAfterNinetyFive(string profile, SisterId sister) =>
        Assert.All(sessions.Of(profile, sister), end => Assert.InRange(end.Seconds, 60, 95.02));

    /// <summary>Everything the Foreman can do is seen: a player who only fights well enough to survive meets all three shifts.</summary>
    [Fact]
    public void AnAveragePlayerSeesHisLastShiftAlmostAlways()
    {
        Assert.InRange(sessions.Of("average", SisterId.Tansy).Count(end => end.Shift == 3), 270, 300);
        Assert.InRange(sessions.Of("average", SisterId.Oda).Count(end => end.Shift == 3), 255, 300);
    }

    private static double WinShare(IReadOnlyCollection<End> ends) =>
        100.0 * ends.Count(end => end.Outcome == SessionOutcome.Victory) / ends.Count;

    public sealed record End(SessionOutcome Outcome, double Seconds, int Score, int Shift);

    /// <summary>Plays every combination once for all tests.</summary>
    public sealed class Sessions
    {
        private const int Count = 300;
        private readonly Dictionary<(string, SisterId), End[]> _ends = new();

        public Sessions()
        {
            foreach (var profile in new[] { "weak", "average", "strong" })
            {
                foreach (var sister in Enum.GetValues<SisterId>())
                {
                    var ends = new End[Count];
                    Parallel.For(0, Count, seed => ends[seed] = Play(sister, BotProfile.Named(profile)!, seed));
                    _ends[(profile, sister)] = ends;
                }
            }
        }

        public End[] Of(string profile, SisterId sister) => _ends[(profile, sister)];

        private static End Play(SisterId sister, BotProfile profile, int seed)
        {
            var battle = new Battle(sister, seed);
            var bot = new BotPlayer(profile, Eye, seed + 1000);
            while (battle.Outcome == SessionOutcome.Running)
            {
                battle.Step(Dt, bot.Step(Dt, battle));
            }

            return new End(battle.Outcome, battle.Elapsed, battle.Score.Score, battle.Foreman.Shift);
        }
    }
}
