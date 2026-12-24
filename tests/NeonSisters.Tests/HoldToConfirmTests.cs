using System;
using NeonSisters.Core;
using Xunit;

namespace NeonSisters.Tests;

public class HoldToConfirmTests
{
    private const double Frame = 1 / 100.0;

    private enum Hand
    {
        Open,
        Fist,
        Lost
    }

    private readonly HoldToConfirm _hold = new();

    /// <summary>Returns the time until the ring was full, or null.</summary>
    private double? Show(Hand hand, double seconds, int target = 0)
    {
        for (var frame = 1; frame <= Math.Round(seconds / Frame); frame++)
        {
            if (_hold.Step(Frame, target, hand == Hand.Fist, hand == Hand.Open))
            {
                return frame * Frame;
            }
        }

        return null;
    }

    [Fact]
    public void AHeldFistConfirmsAfterSevenTenths()
    {
        Show(Hand.Open, 0.3);
        Assert.Equal(0.7, Show(Hand.Fist, 2)!.Value, 1.5 * Frame);
    }

    [Fact]
    public void AFistFromTheLastScreenNeverConfirms()
    {
        Assert.Null(Show(Hand.Fist, 30));
        Assert.Equal(0, _hold.Progress);
    }

    [Theory]
    [InlineData(0.13, false)]
    [InlineData(0.17, true)]
    public void TheHandMustHaveBeenOpenForAMoment(double openFor, bool confirms)
    {
        Show(Hand.Fist, 1);
        Show(Hand.Open, openFor);
        Assert.Equal(confirms, Show(Hand.Fist, 3).HasValue);
    }

    [Fact]
    public void ALostHandIsNotAnOpenHand()
    {
        Show(Hand.Fist, 1);
        Show(Hand.Lost, 2);
        Assert.Null(Show(Hand.Fist, 3));
    }

    [Fact]
    public void EachChoiceNeedsANewFist()
    {
        Show(Hand.Open, 0.3);
        Assert.NotNull(Show(Hand.Fist, 2));
        Assert.Null(Show(Hand.Fist, 5));
        Show(Hand.Open, 0.3);
        Assert.NotNull(Show(Hand.Fist, 2));
    }

    [Fact]
    public void OpeningTheHandEmptiesTheRing()
    {
        Show(Hand.Open, 0.3);
        Assert.Null(Show(Hand.Fist, 0.6));
        Assert.Equal(0.6 / 0.7, _hold.Progress, 0.02);
        Show(Hand.Open, Frame);
        Assert.Equal(0, _hold.Progress);
        Assert.Equal(0.7, Show(Hand.Fist, 2)!.Value, 1.5 * Frame);
    }

    [Fact]
    public void AnotherTargetStartsOverAfterAMoment()
    {
        Show(Hand.Open, 0.3);
        Assert.Null(Show(Hand.Fist, 0.6));
        Assert.Equal(0.85, Show(Hand.Fist, 2, target: 1)!.Value, 2.5 * Frame);
    }

    [Fact]
    public void NothingCanBeConfirmedOffTarget()
    {
        Show(Hand.Open, 0.3, HoldToConfirm.NoTarget);
        Assert.Null(Show(Hand.Fist, 3, HoldToConfirm.NoTarget));
        Assert.Equal(0, _hold.Progress);
    }

    [Theory]
    [InlineData(0.14, false)]
    [InlineData(0.16, true)]
    public void TheHandMustBeOpenForFifteenHundredths(double open, bool counts)
    {
        var hold = new HoldToConfirm();
        const double step = 1 / 200.0;
        for (var time = 0.0; time < open; time += step)
        {
            hold.Step(step, 0, false, true);
        }

        var isDone = false;
        for (var time = 0.0; time < 2; time += step)
        {
            isDone |= hold.Step(step, 0, true, false);
        }

        Assert.Equal(counts, isDone);
    }
}
