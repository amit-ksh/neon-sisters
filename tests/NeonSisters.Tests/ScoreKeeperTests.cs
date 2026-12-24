using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class ScoreKeeperTests
{
    private static ScoreKeeper WithCombo(int combo)
    {
        var score = new ScoreKeeper();
        for (var kill = 0; kill < combo; kill++)
        {
            score.AwardCombo(0);
        }

        return score;
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(4, 1)]
    [InlineData(5, 2)]
    [InlineData(11, 2)]
    [InlineData(12, 3)]
    [InlineData(21, 3)]
    [InlineData(22, 4)]
    [InlineData(34, 4)]
    [InlineData(35, 5)]
    [InlineData(200, 5)]
    public void MultiplierFollowsTheTiers(int combo, int multiplier) => Assert.Equal(multiplier, WithCombo(combo).Multiplier);

    [Fact]
    public void TheKillThatReachesATierIsPaidWithTheNewMultiplier()
    {
        var score = WithCombo(4);
        Assert.Equal(300, score.AwardCombo(100, 1.5));
        Assert.Equal(300, score.Score);
    }

    [Fact]
    public void ComboEndsAfterFourQuietSecondsAndHitsKeepItAlive()
    {
        var score = WithCombo(6);
        Assert.False(score.Step(3.9));
        score.KeepAlive();
        Assert.False(score.Step(3.9));
        Assert.Equal(6, score.Combo);
        Assert.Equal(0.025, score.ComboTimeLeft, 6);
        Assert.True(score.Step(0.2));
        Assert.Equal(0, score.Combo);
        Assert.Equal(0, score.ComboTimeLeft);
        Assert.False(score.Step(10));
        Assert.Equal(6, score.BestCombo);
    }

    [Theory]
    [InlineData(3, 0)]
    [InlineData(7, 0)]
    [InlineData(13, 5)]
    [InlineData(50, 22)]
    public void LostHealthDropsToTheTierBelow(int combo, int expected)
    {
        var score = WithCombo(combo);
        score.Punish();
        Assert.Equal(expected, score.Combo);
    }
}
