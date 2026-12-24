using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class AttackDirectorTests
{
    private readonly AttackDirector _director = new();

    [Fact]
    public void WithoutAGapNobodyMayAttackNotEvenTheFirst()
    {
        Assert.False(_director.MayStart(null, 0));
        _director.Step(1000);
        Assert.False(_director.MayStart(null, 0));
        Assert.Null(AttackDirector.Adjust(null, 1, 30));
    }

    [Fact]
    public void TheFirstAttackMayStartAtOnceAndTheNextAfterTheGap()
    {
        Assert.True(_director.MayStart(2.6, 0));
        _director.CountStart();
        Assert.False(_director.MayStart(2.6, 0));
        _director.Step(2.5);
        Assert.False(_director.MayStart(2.6, 0));
        Assert.True(_director.MayStart(2.5, 0));
        _director.Step(0.1);
        Assert.True(_director.MayStart(2.6, 0));
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    public void TwoAnnouncementsAreTheMost(int telegraphs, bool expected) => Assert.Equal(expected, _director.MayStart(1, telegraphs));

    [Theory]
    [InlineData(5, 0, 2.0)]
    [InlineData(3, 19.9, 2.0)]
    [InlineData(2, 0, 2.7)]
    [InlineData(1, 0, 2.7)]
    [InlineData(5, 20, 1.76)]
    [InlineData(2, 20, 2.376)]
    public void MercyStretchesTheGapByThirtyFivePercentAndPrideShrinksItByTwelve(int pips, double secondsUnhurt, double expected) =>
        Assert.Equal(expected, AttackDirector.Adjust(2.0, pips, secondsUnhurt)!.Value, 9);
}
