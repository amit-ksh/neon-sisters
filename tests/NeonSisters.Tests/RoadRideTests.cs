using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class RoadRideTests
{
    [Theory]
    [InlineData(0, 0)]
    [InlineData(26.9, 0)]
    [InlineData(28.5, 0.5)]
    [InlineData(30, 1)]
    [InlineData(56.9, 1)]
    [InlineData(58.5, 1.5)]
    [InlineData(60, 2)]
    [InlineData(94, 2)]
    public void TravelsOnlyDuringARailMove(double second, float beats) =>
        Assert.Equal(beats, RoadRide.BeatsPassed(WaveScript.NightRoad, second), 3);

    [Fact]
    public void NeverJumpsAndNeverTurnsBack()
    {
        var before = 0f;
        var fastest = 0f;
        for (var step = 1; step <= 95 * 60; step++)
        {
            var now = RoadRide.Metres(RoadRide.BeatsPassed(WaveScript.NightRoad, step / 60.0));
            Assert.True(now >= before);
            fastest = float.Max(fastest, (now - before) * 60);
            before = now;
        }

        // Soft at both ends: one and a half times the mean speed in the middle.
        Assert.InRange(fastest, 21.5f, 22.5f);
        Assert.Equal(2 * RoadRide.MetresPerBeat, before);
    }

    [Fact]
    public void TheRampEndsWhereTheBellGateBegins()
    {
        Assert.Equal(0, RoadRide.Climb(0));
        Assert.Equal(0, RoadRide.Climb(1.5f));
        Assert.Equal(0, RoadRide.Climb(2 - RoadRide.RampMetres / RoadRide.MetresPerBeat), 3);
        Assert.Equal(RoadRide.ClimbMetres / 2, RoadRide.Climb(2 - RoadRide.RampMetres / RoadRide.MetresPerBeat / 2), 3);
        Assert.Equal(RoadRide.ClimbMetres, RoadRide.Climb(2));
    }

    [Theory]
    [InlineData(1, 20, 0)]
    [InlineData(1, 44, RoadRide.ClimbMetres)]
    [InlineData(1.5, 16.5, RoadRide.ClimbMetres / 2)]
    [InlineData(2, 27, 0)]
    public void WhoIsFartherUpTheRampStandsHigher(float beats, float ahead, float rise) => Assert.Equal(rise, RoadRide.Rise(beats, ahead), 3);
}
