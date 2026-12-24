using System;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class CalibrationTrackerTests
{
    private const double FramesPerSecond = 100;
    private static readonly HandReading Steady = new(true, 0.6f, 0.55f, 0.08f);

    private static CalibrationTracker Run(double seconds, Func<double, HandReading> hand)
    {
        var tracker = new CalibrationTracker();
        for (var frame = 0; frame < Math.Round(seconds * FramesPerSecond); frame++)
        {
            tracker.Update(hand(frame / FramesPerSecond), 1 / FramesPerSecond);
        }

        return tracker;
    }

    [Fact]
    public void SteadyHandIsAcceptedAfterEightTenths()
    {
        Assert.False(Run(0.79, _ => Steady).IsDone);
        var done = Run(0.83, _ => Steady);
        Assert.True(done.HasResult);
        Assert.Equal(ActiveZone.FromHand(0.6f, 0.55f, 0.08f), done.Zone);
        Assert.Equal(0.08f, done.HandSize);
        Assert.Equal(1, done.Progress);
        Assert.Equal(0.5, Run(0.41, _ => Steady).Progress, 2);
    }

    [Theory]
    [InlineData(0.028, true)]
    [InlineData(0.032, false)]
    public void SteadyMeansThreePercentOfThePicture(double heights, bool isSteady)
    {
        // Jumps between two places, that far apart, five times a second.
        var step = (float)(heights / HandGeometry.PictureAspect);
        Assert.Equal(isSteady, Run(2, t => Steady with { X = 0.6f + ((int)(t * 10) % 2 == 0 ? 0 : step) }).IsDone);
        Assert.Equal(isSteady, Run(2, t => Steady with { Y = 0.55f + ((int)(t * 10) % 2 == 0 ? 0 : (float)heights) }).IsDone);
    }

    [Fact]
    public void RestlessHandIsTakenAfterFiveSeconds()
    {
        static HandReading Moving(double t) => Steady with { X = 0.2f + 0.1f * (float)t };
        Assert.False(Run(4.98, Moving).IsDone);
        var done = Run(5.02, Moving);
        Assert.True(done.HasResult);
        Assert.InRange(done.Zone.CenterX, 0.69, 0.71);
    }

    [Fact]
    public void TheZoneIsWhereTheHandHasSettled()
    {
        var done = Run(0.83, t => Steady with { Y = 0.55f + 0.03f * (float)t });
        Assert.True(done.HasResult);
        Assert.InRange(done.Zone.CenterY - ActiveZone.FromHand(0.6f, 0.55f, 0.08f).CenterY, 0.022, 0.026);
    }

    [Fact]
    public void AHandThatIsOnlyRememberedDoesNotHoldStill()
    {
        // The camera saw it for 0.6 s, the reading stays for a quarter of a second longer.
        var tracker = new CalibrationTracker();
        for (var frame = 0; frame < 85; frame++)
        {
            tracker.Update(Steady, 1 / FramesPerSecond, frame < 60);
        }

        Assert.False(tracker.IsDone);
        Assert.InRange(tracker.Progress, 0.7, 0.76);
        // A new picture proves that it was there all the time.
        tracker.Update(Steady, 1 / FramesPerSecond);
        Assert.True(tracker.HasResult);
    }

    [Fact]
    public void HandThatWentAwayStillCounts()
    {
        var done = Run(5.02, t => t < 0.5 ? Steady : default);
        Assert.True(done.HasResult);
        Assert.Equal(0.6, done.Zone.CenterX, 5);
    }

    [Fact]
    public void WithoutAnyHandItGivesUpAndSaysSo()
    {
        var done = Run(5.02, _ => default);
        Assert.True(done.IsDone);
        Assert.False(done.HasResult);
        done.Reset();
        Assert.False(done.IsDone);
        Assert.Equal(0, done.Progress);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)] // The arm sank for a moment.
    public void SteadyTimeStartsAgainAfterABreak(bool isLowered)
    {
        var away = isLowered ? Steady with { IsLowered = true } : default;
        Assert.Equal(0, Run(0.55, t => t > 0.5 ? away : Steady).Progress);
        Assert.False(Run(1.2, t => t is > 0.5 and < 0.6 ? away : Steady).IsDone);
        Assert.True(Run(1.5, t => t is > 0.5 and < 0.6 ? away : Steady).HasResult);
    }

    [Fact]
    public void AHangingArmIsNoPlaceToPlay()
    {
        var hanging = new HandReading(true, 0.5f, 0.88f, 0.08f, IsLowered: true);
        var done = Run(5.02, _ => hanging);
        Assert.True(done.IsDone);
        Assert.False(done.HasResult);
    }

    [Fact]
    public void TheNextPlayerIsNotMeasuredWithTheLastOnesHand()
    {
        var tracker = Run(5.02, t => t < 0.5 ? Steady : default);
        Assert.True(tracker.HasResult);
        tracker.Reset();
        for (var frame = 0; frame < 502; frame++)
        {
            tracker.Update(default, 1 / FramesPerSecond);
        }

        Assert.True(tracker.IsDone);
        Assert.False(tracker.HasResult);
    }
}
