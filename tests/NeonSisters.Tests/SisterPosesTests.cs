using System;
using System.Collections.Generic;
using System.Numerics;
using NeonSisters.Fx;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class SisterPosesTests
{
    private const double Drawing = 1 / DrawingClock.PerSecond;

    public static TheoryData<SisterId, SisterMood> Everything
    {
        get
        {
            var data = new TheoryData<SisterId, SisterMood>();
            foreach (var sister in Enum.GetValues<SisterId>())
            {
                foreach (var mood in Enum.GetValues<SisterMood>())
                {
                    data.Add(sister, mood);
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(Everything))]
    public void ThereAreTwelveDrawingsASecond(SisterId sister, SisterMood mood)
    {
        for (var drawing = 0; drawing < 30; drawing++)
        {
            var pose = SisterPoses.Of(sister, mood, drawing * Drawing);
            Assert.Equal(pose, SisterPoses.Of(sister, mood, (drawing + 0.97) * Drawing));
        }
    }

    [Theory]
    [MemberData(nameof(Everything))]
    public void HandsAndFeetAreWithinReachAndNothingSinksIntoTheGround(SisterId sister, SisterMood mood)
    {
        var build = SisterBuild.For(sister);
        for (var drawing = 0; drawing < 40; drawing++)
        {
            var pose = SisterPoses.Of(sister, mood, drawing * Drawing);
            foreach (var foot in new[] { pose.LeftFoot, pose.RightFoot })
            {
                Assert.True(foot.Y >= 0, $"foot at {foot.Y}");
                var leg = (new Vector3(build.HipSide, build.HipHeight - pose.Crouch, 0) - foot - new Vector3(0, build.Ankle, 0)).Length();
                Assert.InRange(leg, 0, (build.Thigh + build.Shin) * 1.13f);
            }

            var arm = (pose.FreeHand - build.Shoulder).Length();
            Assert.True(pose.Hold > 0 || arm <= (build.UpperArm + build.Forearm) * 1.1f, $"free hand {arm} m away in drawing {drawing}");
            var turn = Matrix4x4.CreateRotationZ(pose.WeaponTurn.Z * MathF.PI / 180) * Matrix4x4.CreateRotationX(pose.WeaponTurn.X * MathF.PI / 180) * Matrix4x4.CreateRotationY(pose.WeaponTurn.Y * MathF.PI / 180);
            var right = pose.Weapon + Vector3.Transform(build.RightGrip, turn);
            Assert.InRange((right - build.Shoulder with { X = -build.Shoulder.X }).Length(), 0.02f, (build.UpperArm + build.Forearm) * 1.13f);
        }
    }

    /// <summary>A still picture would look like a dead figure.</summary>
    [Theory]
    [InlineData(SisterMood.Idle)]
    [InlineData(SisterMood.Attack)]
    [InlineData(SisterMood.Guard)]
    [InlineData(SisterMood.Special)]
    [InlineData(SisterMood.Cheer)]
    [InlineData(SisterMood.Defeat)]
    [InlineData(SisterMood.Run)]
    public void EveryMoodMoves(SisterMood mood)
    {
        foreach (var sister in Enum.GetValues<SisterId>())
        {
            var seen = new HashSet<SisterPose>();
            for (var drawing = 0; drawing < 24; drawing++)
            {
                seen.Add(SisterPoses.Of(sister, mood, drawing * Drawing));
            }

            Assert.True(seen.Count >= 2, $"{sister} {mood}");
        }
    }

    [Theory]
    [InlineData(SisterId.Tansy)]
    [InlineData(SisterId.Oda)]
    public void EveryFaceIsUsed(SisterId sister)
    {
        var faces = new HashSet<SisterFace>();
        foreach (var mood in Enum.GetValues<SisterMood>())
        {
            for (var drawing = 0; drawing < 12; drawing++)
            {
                faces.Add(SisterPoses.Of(sister, mood, drawing * Drawing).Face);
            }
        }

        Assert.Equal(4, faces.Count);
    }

    /// <summary>The ring appears after the delay of the weapon, and then the bell must be down.</summary>
    [Fact]
    public void TheBellIsDownWhenTheRingComes()
    {
        var ring = SisterPoses.Of(SisterId.Oda, SisterMood.Attack, SisterStats.Oda.ImpactDelaySeconds);
        Assert.True(ring.WeaponTurn.X > 60, $"{ring.WeaponTurn.X}");
        Assert.True(SisterPoses.Of(SisterId.Oda, SisterMood.Attack, 0.7).WeaponTurn.X < -40);
        // It rests on the street for one more drawing, so that the eye can see it.
        Assert.True(SisterPoses.Of(SisterId.Oda, SisterMood.Attack, SisterStats.Oda.ImpactDelaySeconds + Drawing).WeaponTurn.X > 60);
    }

    [Theory]
    [InlineData(SisterId.Tansy)]
    [InlineData(SisterId.Oda)]
    public void ASpecialDrawsBackAndThenGoesForward(SisterId sister)
    {
        var back = SisterPoses.Of(sister, SisterMood.Special, 0);
        var forward = SisterPoses.Of(sister, SisterMood.Special, 4 * Drawing);
        Assert.True(back.Lean < -10 && forward.Lean > 15);
        Assert.True(sister == SisterId.Oda ? forward.Weapon.Y < back.Weapon.Y - 0.3f : forward.FreeHand.Z > back.FreeHand.Z + 0.4f);
    }

    [Fact]
    public void ANewMoodGrowsOutOfTheOldPoseButABlowDoesNotWait()
    {
        var before = SisterPoses.Of(SisterId.Oda, SisterMood.Idle, 0);
        var guard = SisterPoses.Of(SisterId.Oda, SisterMood.Guard, 0);
        var first = SisterPoses.Of(SisterId.Oda, SisterMood.Guard, 0, before);
        Assert.Equal((before.Crouch + guard.Crouch) / 2, first.Crouch, 4);
        Assert.Equal(guard.Face, first.Face);
        Assert.Equal(SisterPoses.Of(SisterId.Oda, SisterMood.Guard, Drawing), SisterPoses.Of(SisterId.Oda, SisterMood.Guard, Drawing, before));
        Assert.Equal(SisterPoses.Of(SisterId.Oda, SisterMood.Hurt, 0), SisterPoses.Of(SisterId.Oda, SisterMood.Hurt, 0, before));
        Assert.Equal(SisterPoses.Of(SisterId.Oda, SisterMood.Attack, 0), SisterPoses.Of(SisterId.Oda, SisterMood.Attack, 0, before));
    }
}
