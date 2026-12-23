using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class GestureActionMapperTests
{
    [Fact]
    public void EnteringFistShootsOnceUntilReleased()
    {
        var mapper = new GestureActionMapper();
        mapper.Update(GestureKind.OpenPalm, 0.9f);
        mapper.Update(GestureKind.ClosedFist, 0.9f);
        Assert.True(mapper.ShootPressed);
        mapper.Update(GestureKind.ClosedFist, 0.9f);
        Assert.False(mapper.ShootPressed);
        mapper.Update(GestureKind.None, 0.9f);
        mapper.Update(GestureKind.ClosedFist, 0.9f);
        Assert.True(mapper.ShootPressed);
    }

    [Fact]
    public void LowConfidenceGestureIsIgnored()
    {
        var mapper = new GestureActionMapper(0.6f);
        mapper.Update(GestureKind.ClosedFist, 0.4f);
        Assert.False(mapper.ShootPressed);
        Assert.Equal(GestureKind.None, mapper.Current);
    }

    [Fact]
    public void OpenPalmHoldsShieldAcrossPackets()
    {
        var mapper = new GestureActionMapper();
        mapper.Update(GestureKind.OpenPalm, 0.8f);
        mapper.ClearPresses();
        Assert.True(mapper.ShieldHeld);
        mapper.Update(GestureKind.ClosedFist, 0.8f);
        Assert.False(mapper.ShieldHeld);
    }

    [Fact]
    public void ClearPressesDropsOneFrameFlagsOnly()
    {
        var mapper = new GestureActionMapper();
        mapper.Update(GestureKind.Victory, 1f);
        Assert.True(mapper.SpecialPressed);
        mapper.ClearPresses();
        Assert.False(mapper.SpecialPressed);
        Assert.Equal(GestureKind.Victory, mapper.Current);
    }

    [Fact]
    public void ResetForgetsPreviousGesture()
    {
        var mapper = new GestureActionMapper();
        mapper.Update(GestureKind.ClosedFist, 1f);
        mapper.Reset();
        mapper.Update(GestureKind.ClosedFist, 1f);
        Assert.True(mapper.ShootPressed);
    }
}
