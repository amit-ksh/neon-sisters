using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class GestureStabilizerTests
{
    private const double Fine = 1000;

    /// <summary>Feeds one shape at a packet rate and returns the seconds until the expected shape is stable (or -1).</summary>
    private static double SecondsUntil(GestureStabilizer stabilizer, GestureKind shown, GestureKind expected, double rate, double start)
    {
        for (var packet = 0; packet < rate; packet++)
        {
            var time = start + packet / rate;
            if (stabilizer.Update(shown, time) == expected)
            {
                return time - start;
            }
        }

        return -1;
    }

    private static GestureStabilizer Holding(GestureKind kind, double until)
    {
        var stabilizer = new GestureStabilizer();
        SecondsUntil(stabilizer, kind, kind, Fine, until - 0.2);
        for (var packet = 1; packet <= 100; packet++)
        {
            stabilizer.Update(kind, until - (100 - packet) / Fine);
        }

        Assert.Equal(kind, stabilizer.Stable);
        return stabilizer;
    }

    [Theory]
    [InlineData(GestureKind.ClosedFist, 0.050)]
    [InlineData(GestureKind.OpenPalm, 0.060)]
    [InlineData(GestureKind.Victory, 0.060)]
    public void ShapeTurnsOnAfterItsDelay(GestureKind kind, double delay) =>
        Assert.InRange(SecondsUntil(new GestureStabilizer(), kind, kind, Fine, 1), delay - 1e-6, delay + 1.5 / Fine);

    [Theory]
    [InlineData(GestureKind.ClosedFist, 0.120)]
    [InlineData(GestureKind.OpenPalm, 0.150)]
    [InlineData(GestureKind.Victory, 0.120)]
    public void LosingTheShapeTakesLonger(GestureKind kind, double delay) =>
        Assert.InRange(SecondsUntil(Holding(kind, 5), GestureKind.None, GestureKind.None, Fine, 5), delay - 1e-6, delay + 1.5 / Fine);

    [Theory]
    [InlineData(15, 1 / 15.0)]
    [InlineData(30, 2 / 30.0)]
    public void SlowCamerasNeedTwoPackets(double rate, double expected) =>
        Assert.Equal(expected, SecondsUntil(new GestureStabilizer(), GestureKind.ClosedFist, GestureKind.ClosedFist, rate, 0), 6);

    [Fact]
    public void OneBadPacketNeverSwitches()
    {
        var stabilizer = Holding(GestureKind.ClosedFist, 1);
        // A long gap around the bad packet: time alone would be enough, but one packet is not.
        Assert.Equal(GestureKind.ClosedFist, stabilizer.Update(GestureKind.Victory, 1.24));
        Assert.Equal(GestureKind.ClosedFist, stabilizer.Update(GestureKind.ClosedFist, 1.48));
        Assert.Equal(GestureKind.ClosedFist, stabilizer.Update(GestureKind.None, 1.72));
        Assert.Equal(GestureKind.ClosedFist, stabilizer.Update(GestureKind.ClosedFist, 1.96));
    }

    [Fact]
    public void NewShapeReplacesTheOldOneAtOnce()
    {
        var stabilizer = Holding(GestureKind.ClosedFist, 5);
        Assert.InRange(SecondsUntil(stabilizer, GestureKind.OpenPalm, GestureKind.OpenPalm, Fine, 5), 0.06 - 1e-6, 0.0615);
    }

    [Fact]
    public void FlickeringShapesCannotHoldTheTriggerDown()
    {
        var stabilizer = Holding(GestureKind.ClosedFist, 1);
        var flicker = new[] { GestureKind.None, GestureKind.Victory, GestureKind.OpenPalm };
        for (var packet = 1; packet <= 5; packet++)
        {
            stabilizer.Update(flicker[packet % 3], 1 + packet / 30.0);
        }

        Assert.Equal(GestureKind.None, stabilizer.Stable);
    }

    [Theory]
    [InlineData(GestureKind.ThumbUp)]
    [InlineData(GestureKind.ThumbDown)]
    [InlineData(GestureKind.PointingUp)]
    [InlineData(GestureKind.LoveYou)]
    public void UnusedShapesAreAimOnly(GestureKind kind)
    {
        var stabilizer = new GestureStabilizer();
        Assert.Equal(-1, SecondsUntil(stabilizer, kind, kind, 30, 0));
        Assert.Equal(GestureKind.None, stabilizer.Stable);
    }

    [Fact]
    public void RemembersWhenTheShapeWasFirstShown()
    {
        var stabilizer = new GestureStabilizer();
        SecondsUntil(stabilizer, GestureKind.Victory, GestureKind.Victory, 30, 3);
        Assert.Equal(3, stabilizer.StableSince, 6);
    }

    [Fact]
    public void KnowsWhetherTheShapeIsReallyShown()
    {
        var stabilizer = Holding(GestureKind.Victory, 2);
        stabilizer.Update(GestureKind.None, 2.05);
        Assert.Equal(GestureKind.Victory, stabilizer.Stable);
        Assert.Equal(2, stabilizer.StableSeenAt, 6);
    }

    [Fact]
    public void ResetStartsTheTimersAgain()
    {
        var stabilizer = Holding(GestureKind.Victory, 2);
        stabilizer.Reset();
        stabilizer.Update(GestureKind.None, 7);
        Assert.Equal((7.0, 7.0), (stabilizer.StableSince, stabilizer.StableSeenAt));
    }
}
