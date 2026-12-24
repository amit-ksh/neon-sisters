using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class ActiveZoneTests
{
    [Theory]
    [InlineData(0.08, 0.28, 0.24)]
    [InlineData(0.12, 0.42, 0.36)]
    [InlineData(0.01, 0.17, 0.14)]
    [InlineData(0.50, 0.62, 0.53)]
    public void SizeFollowsTheHandWithinLimits(double handSize, double width, double height)
    {
        var zone = ActiveZone.FromHand(0.5, 0.5, handSize);
        Assert.Equal(width, zone.Width, 6);
        Assert.Equal(height, zone.Height, 6);
    }

    [Fact]
    public void CentreIsALittleBelowTheHand()
    {
        var zone = ActiveZone.FromHand(0.4, 0.55, 0.08);
        Assert.Equal(0.40, zone.CenterX, 6);
        Assert.Equal(0.57, zone.CenterY, 6);
        Assert.Equal(zone with { CenterX = 0.5, CenterY = 0.5 }, ActiveZone.InTheMiddle(0.08));
    }

    [Theory]
    [InlineData(0.0, 0.0, 0.18, 0.16)]
    [InlineData(1.0, 1.0, 0.82, 0.84)]
    public void StaysInsideThePictureWithSomeRoom(double x, double y, double centerX, double centerY)
    {
        var zone = ActiveZone.FromHand(x, y, 0.08);
        Assert.Equal(centerX, zone.CenterX, 6);
        Assert.Equal(centerY, zone.CenterY, 6);
    }

    [Fact]
    public void MapsItsCornersToTheScreenCorners()
    {
        var zone = new ActiveZone(0.6, 0.4, 0.2, 0.1);
        Assert.Equal(0.0, zone.Map(0.5, 0.35).X, 9);
        Assert.Equal(0.0, zone.Map(0.5, 0.35).Y, 9);
        Assert.Equal(1.0, zone.Map(0.7, 0.45).X, 9);
        Assert.Equal(1.0, zone.Map(0.7, 0.45).Y, 9);
        Assert.Equal((0.0, 1.0), zone.Map(-1, 2));
    }

    [Fact]
    public void IsDraggedOnlyBeyondTheSlack()
    {
        var zone = new ActiveZone(0.5, 0.5, 0.2, 0.2);
        // Half the zone plus 15 % of it: 0.13 from the centre.
        Assert.Equal(zone, zone.Follow(0.629, 0.371));
        var dragged = zone.Follow(0.65, 0.35);
        Assert.Equal(0.52, dragged.CenterX, 6);
        Assert.Equal(0.48, dragged.CenterY, 6);
        Assert.Equal(0.2, dragged.Width, 9);
    }

    [Fact]
    public void MovesToAHandItDoesNotReachButOnlyInThatDirection()
    {
        var zone = new ActiveZone(0.5, 0.5, 0.2, 0.2);
        Assert.Equal(zone, zone.Reaching(0.629, 0.371));
        Assert.Equal(zone with { CenterX = 0.3 }, zone.Reaching(0.3, 0.45));
        Assert.Equal(zone with { CenterY = 0.32 }, zone.Reaching(0.55, 0.3));
        Assert.Equal(new ActiveZone(0.7, 0.72, 0.2, 0.2), zone.Reaching(0.7, 0.7));
    }

    [Fact]
    public void IsNeverDraggedOutOfThePicture()
    {
        var zone = ActiveZone.InTheMiddle(0.08).Follow(1.4, -0.4);
        Assert.Equal(1 - 0.04 - 0.14, zone.CenterX, 6);
        Assert.Equal(0.04 + 0.12, zone.CenterY, 6);
    }
}
