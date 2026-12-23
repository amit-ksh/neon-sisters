using System;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class GestureMathTests
{
    [Fact]
    public void CentreMapsToCentre()
    {
        var (x, y) = GestureMath.CameraToScreen(0.5, 0.5, 0.15, mirrorX: false);
        Assert.Equal(0.5, x, 9);
        Assert.Equal(0.5, y, 9);
    }

    [Fact]
    public void ActiveZoneEdgesReachScreenEdges()
    {
        var (x0, y0) = GestureMath.CameraToScreen(0.15, 0.15, 0.15, false);
        var (x1, y1) = GestureMath.CameraToScreen(0.85, 0.85, 0.15, false);
        Assert.Equal(0.0, x0, 9);
        Assert.Equal(0.0, y0, 9);
        Assert.Equal(1.0, x1, 9);
        Assert.Equal(1.0, y1, 9);
    }

    [Fact]
    public void OutsideActiveZoneIsClamped()
    {
        var (x, y) = GestureMath.CameraToScreen(-0.2, 1.3, 0.15, false);
        Assert.Equal(0.0, x);
        Assert.Equal(1.0, y);
    }

    [Fact]
    public void MirrorFlipsOnlyX()
    {
        var (x, y) = GestureMath.CameraToScreen(0.3, 0.3, 0.0, mirrorX: true);
        Assert.Equal(0.7, x, 9);
        Assert.Equal(0.3, y, 9);
    }

    [Theory]
    [InlineData(-0.01)]
    [InlineData(0.5)]
    [InlineData(double.NaN)]
    public void InvalidMarginThrows(double margin)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => GestureMath.CameraToScreen(0.5, 0.5, margin, false));
    }
}
