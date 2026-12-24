using NeonSisters.Fx;
using Xunit;

namespace NeonSisters.Tests;

public class QualityGovernorTests
{
    private static int Run(QualityGovernor governor, double seconds, double framesPerSecond)
    {
        var changes = 0;
        for (var frame = 0; frame < seconds * framesPerSecond; frame++)
        {
            changes += governor.Step(1 / framesPerSecond) ? 1 : 0;
        }

        return changes;
    }

    [Theory]
    [InlineData(null, false, true)]
    [InlineData(null, true, false)]
    [InlineData("high", true, true)]
    [InlineData("LOW", false, false)]
    [InlineData("best", false, true)]
    [InlineData("best", true, false)]
    public void TheFirstTierFollowsTheWishAndTheGraphics(string? wish, bool isIntegrated, bool isHigh) =>
        Assert.Equal(isHigh, new QualityGovernor(wish, isIntegrated).IsHigh);

    [Fact]
    public void ASlowPictureGoesDownOnceAndStaysThere()
    {
        var governor = new QualityGovernor(null, false);
        Assert.Equal(0, Run(governor, QualityGovernor.WarmUpSeconds + 2.9, 50));
        Assert.True(governor.IsHigh);
        Assert.Equal(1, Run(governor, 0.3, 50));
        Assert.False(governor.IsHigh);
        Assert.Equal(0, Run(governor, 60, 144));
        Assert.False(governor.IsHigh);
    }

    [Theory]
    [InlineData(54, false)]
    [InlineData(56, true)]
    [InlineData(144, true)]
    public void TheLimitIsFiftyFiveFrames(double framesPerSecond, bool staysHigh)
    {
        var governor = new QualityGovernor(null, false);
        Run(governor, 30, framesPerSecond);
        Assert.Equal(staysHigh, governor.IsHigh);
    }

    [Fact]
    public void AShortHitchOrLoadingDoesNotCount()
    {
        var governor = new QualityGovernor(null, false);
        Run(governor, 4.5, 5);
        Run(governor, 10, 60);
        Run(governor, 0.2, 10);
        Run(governor, 10, 60);
        Assert.True(governor.IsHigh);
    }

    [Fact]
    public void WhatWasMeasuredWhileHiddenIsForgotten()
    {
        var governor = new QualityGovernor(null, false);
        Run(governor, QualityGovernor.WarmUpSeconds, 60);
        governor.Forget();
        for (var visit = 0; visit < 10; visit++)
        {
            Run(governor, 2.5, 5);
            governor.Forget();
        }

        Assert.True(governor.IsHigh);
    }

    [Fact]
    public void OneLongHitchIsNotASlowPicture()
    {
        var governor = new QualityGovernor(null, false);
        Run(governor, 20, 60);
        Assert.False(governor.Step(0.3));
        Assert.Equal(0, Run(governor, 20, 60));
        Assert.True(governor.IsHigh);
    }

    [Theory]
    [InlineData(50, 50, true)]
    [InlineData(50, 44, false)]
    [InlineData(60, 54, false)]
    [InlineData(144, 56, true)]
    [InlineData(0, 54, false)]
    public void ASlowScreenIsNoReasonForAPlainPicture(double screenRate, double framesPerSecond, bool staysHigh)
    {
        var governor = new QualityGovernor(null, false, screenRate);
        Assert.Equal(staysHigh ? 0 : 1, Run(governor, 30, framesPerSecond));
        Assert.Equal(staysHigh, governor.IsHigh);
    }

    [Fact]
    public void FastFramesBeforeABreakDoNotHideSlowOnesAfterIt()
    {
        var governor = new QualityGovernor(null, false);
        Run(governor, QualityGovernor.WarmUpSeconds + 2.9, 144);
        governor.Forget();
        Assert.Equal(1, Run(governor, QualityGovernor.PatienceSeconds + 0.1, 50));
    }

    [Theory]
    [InlineData("high", true)]
    [InlineData("low", false)]
    public void AForcedTierNeverChanges(string wish, bool isHigh)
    {
        var governor = new QualityGovernor(wish, false);
        Assert.Equal(0, Run(governor, 60, 10));
        Assert.Equal(isHigh, governor.IsHigh);
    }
}
