using System;
using System.Numerics;
using NeonSisters.Fx;
using Xunit;

namespace NeonSisters.Tests;

public class LimbTests
{
    private static readonly Vector3 Root = new(0.2f, 1, 0.1f);

    [Theory]
    [InlineData(0.3f, 0)]
    [InlineData(0.45f, 0.1f)]
    [InlineData(-0.2f, -0.3f)]
    public void BothPartsKeepTheirLength(float down, float forward)
    {
        var end = Root + new Vector3(0.05f, -down, forward);
        var joint = Limb.Joint(Root, end, 0.27f, 0.25f, Vector3.UnitZ);
        Assert.Equal(0.27f, (joint - Root).Length(), 3);
        Assert.Equal(0.25f, (joint - end).Length(), 3);
    }

    [Fact]
    public void TheJointPointsTheWayItIsTold()
    {
        var end = Root - Vector3.UnitY * 0.4f;
        Assert.True(Limb.Joint(Root, end, 0.27f, 0.25f, Vector3.UnitZ).Z > Root.Z + 0.1f);
        Assert.True(Limb.Joint(Root, end, 0.27f, 0.25f, -Vector3.UnitZ).Z < Root.Z - 0.1f);
    }

    [Fact]
    public void OutOfReachItIsStretchedAndNotBroken()
    {
        var joint = Limb.Joint(Root, Root - Vector3.UnitY * 0.8f, 0.3f, 0.3f, Vector3.UnitZ);
        Assert.Equal(0.6f, joint.Y, 0.01);
        Assert.InRange(joint.Z - Root.Z, 0, 0.03);
        // Folded together, or bent along its own way: still a number.
        foreach (var end in new[] { Root, Root + Vector3.UnitZ * 0.3f })
        {
            var strange = Limb.Joint(Root, end, 0.3f, 0.3f, Vector3.UnitZ);
            Assert.True(float.IsFinite(strange.X + strange.Y + strange.Z));
        }
    }
}
