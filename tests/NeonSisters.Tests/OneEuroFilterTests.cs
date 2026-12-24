using System;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class OneEuroFilterTests
{
    [Fact]
    public void FirstSampleIsReturnedUnchanged()
    {
        var filter = new OneEuroFilter();
        Assert.Equal(0.42, filter.Filter(0.42, 0));
    }

    [Fact]
    public void ConstantInputStaysConstant()
    {
        var filter = new OneEuroFilter(1.0, 1.0);
        double output = 0;
        for (var i = 0; i < 60; i++)
        {
            output = filter.Filter(0.5, i / 30.0);
        }

        Assert.Equal(0.5, output, 9);
    }

    [Fact]
    public void JitterIsReduced()
    {
        var filter = new OneEuroFilter(1.0, 0.0);
        var random = new Random(1);
        double rawVariance = 0, filteredVariance = 0;
        filter.Filter(0.5, 0);
        for (var i = 1; i <= 300; i++)
        {
            var raw = 0.5 + (random.NextDouble() - 0.5) * 0.02;
            var filtered = filter.Filter(raw, i / 30.0);
            rawVariance += (raw - 0.5) * (raw - 0.5);
            filteredVariance += (filtered - 0.5) * (filtered - 0.5);
        }

        Assert.True(filteredVariance < rawVariance * 0.5, $"filtered {filteredVariance} vs raw {rawVariance}");
    }

    [Fact]
    public void HigherBetaFollowsFastMovementMoreClosely()
    {
        var slow = new OneEuroFilter(1.0, 0.0);
        var fast = new OneEuroFilter(1.0, 5.0);
        double slowOut = 0, fastOut = 0;
        for (var i = 0; i <= 10; i++)
        {
            var value = i * 0.05;
            slowOut = slow.Filter(value, i / 30.0);
            fastOut = fast.Filter(value, i / 30.0);
        }

        Assert.True(Math.Abs(0.5 - fastOut) < Math.Abs(0.5 - slowOut));
    }

    [Fact]
    public void TheSecondSampleFollowsThePublishedFormula()
    {
        // From 0 to 1 in 0.1 s: speed 10, smoothed at 1 Hz to 10 * 0.38587 = 3.8587, so the cutoff is 1 + 2 * 3.8587
        // = 8.7174 Hz and the share of the new value 1 / (1 + 1 / (2 pi * 8.7174 * 0.1)) = 0.84562.
        var filter = new OneEuroFilter(1.0, 2.0);
        filter.Filter(0, 0);
        Assert.Equal(0.84562, filter.Filter(1, 0.1), 4);
    }

    [Fact]
    public void NonIncreasingTimestampReturnsPreviousOutput()
    {
        var filter = new OneEuroFilter();
        filter.Filter(0.1, 1.0);
        var previous = filter.Filter(0.2, 1.1);
        Assert.Equal(previous, filter.Filter(0.9, 1.1));
        Assert.Equal(previous, filter.Filter(0.9, 1.0));
    }

    [Fact]
    public void ResetStartsFresh()
    {
        var filter = new OneEuroFilter();
        filter.Filter(0.1, 0);
        filter.Filter(0.2, 0.1);
        filter.Reset();
        Assert.Equal(0.8, filter.Filter(0.8, 5));
    }

    [Theory]
    [InlineData(0, 0, 1)]
    [InlineData(-1, 0, 1)]
    [InlineData(1, -0.1, 1)]
    [InlineData(1, 0, 0)]
    [InlineData(double.NaN, 0, 1)]
    public void InvalidParametersThrow(double minCutoff, double beta, double derivativeCutoff)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new OneEuroFilter(minCutoff, beta, derivativeCutoff));
    }
}
