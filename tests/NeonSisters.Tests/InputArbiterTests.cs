using System;
using NeonSisters.Core;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class InputArbiterTests
{
    private const double Frame = 1 / 60.0;

    private static void Run(InputArbiter arbiter, bool hand, bool mouse, double seconds, double packetAge = 0)
    {
        for (var frame = 0; frame < Math.Round(seconds / Frame); frame++)
        {
            arbiter.Update(hand, mouse, packetAge, Frame);
        }
    }

    [Fact]
    public void HandTakesOverAndMouseWinsForTwoSeconds()
    {
        var arbiter = new InputArbiter();
        Assert.Equal(InputSource.Mouse, arbiter.Source);
        Run(arbiter, true, false, 0.1);
        Assert.Equal(InputSource.Gesture, arbiter.Source);
        Assert.True(arbiter.Update(true, true, 0, Frame));
        Assert.Equal(InputSource.Mouse, arbiter.Source);
        Run(arbiter, true, false, 1.9);
        Assert.Equal(InputSource.Mouse, arbiter.Source);
        Run(arbiter, true, false, 0.2);
        Assert.Equal(InputSource.Gesture, arbiter.Source);
    }

    [Fact]
    public void LostHandStaysInChargeAndCountsAbsence()
    {
        var arbiter = new InputArbiter(0.25);
        Run(arbiter, true, false, 1);
        Assert.True(arbiter.IsPresent);
        Run(arbiter, false, false, 0.75);
        Assert.Equal(InputSource.Gesture, arbiter.Source);
        Assert.InRange(arbiter.AbsentSeconds, 0.99, 1.02);
        Run(arbiter, true, false, 0.1);
        Assert.True(arbiter.IsPresent);
    }

    [Fact]
    public void SilentTrackerStopsTheCountdownForTwentySeconds()
    {
        var arbiter = new InputArbiter(0.25);
        Run(arbiter, true, false, 1);
        Run(arbiter, false, false, 0.75, packetAge: 0.99);
        Assert.False(arbiter.TrackerDown);
        Run(arbiter, false, false, 19.8, packetAge: 1.01);
        Assert.True(arbiter.TrackerDown);
        Assert.InRange(arbiter.AbsentSeconds, 0.99, 1.05);
        Run(arbiter, false, false, 1.2, packetAge: 20);
        Assert.InRange(arbiter.AbsentSeconds, 1.9, 2.1);
    }

    [Fact]
    public void PacketsWithoutHandsAreAMissingPlayer()
    {
        var arbiter = new InputArbiter(0.25);
        Run(arbiter, true, false, 1);
        Run(arbiter, false, false, 5, packetAge: 0.03);
        Assert.False(arbiter.TrackerDown);
        Assert.InRange(arbiter.AbsentSeconds, 5.2, 5.3);
    }

    [Fact]
    public void MouseWorksAtOnceWhileTheTrackerIsDown()
    {
        var arbiter = new InputArbiter(0.25);
        Run(arbiter, true, false, 1);
        Run(arbiter, false, false, 3, packetAge: 9);
        arbiter.Update(false, true, 9, Frame);
        Assert.Equal(InputSource.Mouse, arbiter.Source);
        Assert.False(arbiter.TrackerDown);
        Assert.True(arbiter.IsPresent);
    }

    [Fact]
    public void MousePlayerIsGoneOnlyAfterALongPause()
    {
        var arbiter = new InputArbiter();
        Assert.False(arbiter.IsPresent);
        arbiter.Update(false, true, double.PositiveInfinity, Frame);
        Run(arbiter, false, false, 18.9, double.PositiveInfinity);
        Assert.True(arbiter.IsPresent);
        // 20 s without the mouse are 1 s of absence, so the same pause and countdown follow as with the hand.
        Run(arbiter, false, false, 1.1, double.PositiveInfinity);
        Assert.InRange(arbiter.AbsentSeconds, 0.95, 1.05);
    }

    [Fact]
    public void AHandThatPassesByDoesNotEndTheVisitOfAMousePlayer()
    {
        var arbiter = new InputArbiter(0.25);
        arbiter.Update(false, true, 0.03, Frame);
        Run(arbiter, false, false, 3, 0.03);
        Run(arbiter, true, false, 0.1, 0.03);
        Assert.Equal(InputSource.Gesture, arbiter.Source);
        Run(arbiter, false, false, 15.8, 0.03);
        Assert.True(arbiter.IsPresent);
        Run(arbiter, false, false, 1.1, 0.03);
        Assert.InRange(arbiter.AbsentSeconds, 0.95, 1.05);
    }

    /// <summary>The game is paused and counts down. Somebody's hand passes: the 5 s start again from there.</summary>
    [Fact]
    public void AHandThatPassesAPausedMousePlayerStartsTheCountdownAgain()
    {
        var arbiter = new InputArbiter(HandPipeline.HandLostSeconds);
        arbiter.Update(false, true, 0.03, Frame);
        Run(arbiter, false, false, 22, 0.03);
        Assert.InRange(arbiter.AbsentSeconds, 2.9, 3.1);
        Run(arbiter, true, false, 0.1, 0.03);
        Assert.Equal(0, arbiter.AbsentSeconds);
        Run(arbiter, false, false, 1, 0.03);
        Assert.InRange(arbiter.AbsentSeconds, 0.95, 1.3);
    }

    [Theory]
    [InlineData(11.5, false)]
    [InlineData(12.5, true)]
    public void MouseCountsFromTwelvePixelsOn(double pixels, bool counts)
    {
        var activity = new MouseActivity();
        activity.AddMotion(pixels);
        Assert.Equal(counts, activity.Consume(Frame));
    }

    [Fact]
    public void ShakenTableIsNotAMouse()
    {
        var activity = new MouseActivity();
        for (var frame = 0; frame < 600; frame++)
        {
            if (frame % 10 == 0)
            {
                activity.AddMotion(1.5);
            }

            Assert.False(activity.Consume(Frame));
        }
    }

    [Fact]
    public void SlowButRealMovementCounts()
    {
        var activity = new MouseActivity();
        var used = false;
        for (var frame = 0; frame < 60; frame++)
        {
            activity.AddMotion(1.5);
            used |= activity.Consume(Frame);
        }

        Assert.True(used);
        activity.Consume(1);
        activity.AddPress();
        Assert.True(activity.Consume(Frame));
        Assert.False(activity.Consume(Frame));
    }

    [Fact]
    public void LaunchOptionsReadBothForms()
    {
        var options = LaunchOptions.Parse(["--no-sidecar", "--port", "5000", "--bot=strong", "--state-log=C:/a b/c.jsonl", "--calm", "--seed", "-3", "--unknown", "x"]);
        Assert.True(options.NoSidecar);
        Assert.True(options.Calm);
        Assert.Equal(5000, options.Port);
        Assert.Equal("strong", options.Bot);
        Assert.Equal(-3, options.Seed);
        Assert.Equal("C:/a b/c.jsonl", options.StateLogPath);
        Assert.Null(options.Goto);
    }

    [Fact]
    public void BadLaunchOptionsFallBack()
    {
        var options = LaunchOptions.Parse(["--port=99999999", "--bot=", "--bench=-1", "--goto=", "--seed=1e99"]);
        Assert.Equal(LaunchOptions.DefaultPort, options.Port);
        Assert.Null(options.Bot);
        Assert.Equal(0, options.BenchSeconds);
        Assert.Null(options.Goto);
        Assert.Null(options.Seed);
    }
}
