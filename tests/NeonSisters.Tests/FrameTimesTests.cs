using NeonSisters.Core;
using Xunit;

namespace NeonSisters.Tests;

public class FrameTimesTests
{
    private static FrameTimes Of(int count, double seconds, int slow = 0, double slowSeconds = 0)
    {
        var times = new FrameTimes(10_000);
        for (var frame = 0; frame < count; frame++)
        {
            times.Add(frame < slow ? slowSeconds : seconds);
        }

        return times;
    }

    [Fact]
    public void AverageAndPercentilesAreThoseOfTheFrames()
    {
        var times = new FrameTimes(100);
        for (var frame = 100; frame >= 1; frame--)
        {
            times.Add(frame / 1000.0);
        }

        Assert.Equal(100, times.Count);
        Assert.Equal(100 / 5.05, times.FramesPerSecond, 6);
        Assert.Equal(0.050, times.Percentile(0.5));
        Assert.Equal(0.099, times.Percentile(0.99));
        Assert.Equal(0.100, times.Percentile(1));
        Assert.Equal(0.001, times.Percentile(0));
    }

    [Theory]
    [InlineData(0.016, 0, 0, true)]
    [InlineData(0.017, 0, 0, false)]
    [InlineData(0.010, 9, 0.040, true)]
    [InlineData(0.010, 11, 0.040, false)]
    public void SixtyFramesAndFewSlowOnes(double seconds, int slow, double slowSeconds, bool isGood) =>
        Assert.Equal(isGood, Of(1000, seconds, slow, slowSeconds).IsGoodEnough);

    [Fact]
    public void NothingMeasuredIsNotGood()
    {
        var times = new FrameTimes(10);
        Assert.False(times.IsGoodEnough);
        Assert.Equal(0, times.Percentile(0.99));
    }

    [Fact]
    public void WhatDoesNotFitIsLeftOut()
    {
        var times = new FrameTimes(2);
        times.Add(1);
        times.Add(1);
        times.Add(9);
        Assert.Equal(2, times.Total);
        Assert.True(times.IsFull);
    }
}
