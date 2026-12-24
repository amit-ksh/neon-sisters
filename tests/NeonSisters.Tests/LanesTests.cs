using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class LanesTests
{
    [Theory]
    [InlineData(1, -2.4f, -6.4f)]
    [InlineData(2, -0.9f, -3.0f)]
    [InlineData(3, 0.6f, 0.6f)]
    [InlineData(4, 2.1f, 4.2f)]
    [InlineData(5, 3.6f, 7.6f)]
    public void LanesRunStraightFromTheirFarEndToTheFrontLine(int lane, float near, float far)
    {
        Assert.Equal(near, Lanes.X(lane, 6), 4);
        Assert.Equal(near, Lanes.X(lane, 2), 4);
        Assert.Equal((near + far) / 2, Lanes.X(lane, 16), 4);
        Assert.Equal(far, Lanes.X(lane, 26), 4);
        Assert.Equal(far, Lanes.X(lane, 40), 4);
    }
}
