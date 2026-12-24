using System;
using System.Numerics;
using NeonSisters.Fx;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

/// <summary>What the player sees of the boss is where the boss can be hit.</summary>
public class ForemanPoseTests
{
    private const double Step = 1 / 60.0;

    private readonly Foreman _foreman = new(new Random(3), 7);

    public ForemanPoseTests() => _foreman.Arrive();

    private void RunUntil(Func<bool> isThere)
    {
        for (var step = 0; step < 3600 && !isThere(); step++)
        {
            _foreman.Step(Step, Step, true);
        }

        Assert.True(isThere());
    }

    private void Hurt(float damage)
    {
        RunUntil(() => _foreman.IsFighting);
        _foreman.Hit(ForemanPart.Face, new Blow { Damage = damage });
    }

    /// <summary>The middle of the fire, turned and moved as the picture does it.</summary>
    private Vector3 Fire()
    {
        var pose = ForemanPose.Of(_foreman);
        var turn = Matrix4x4.CreateRotationZ(pose.Roll * MathF.PI / 180) * Matrix4x4.CreateRotationX(pose.Lean * ForemanPose.BellyShare * MathF.PI / 180);
        return Vector3.Transform(new Vector3(0, ForemanPose.FireHeight, ForemanPose.FireForward), turn)
            + new Vector3(0, pose.BodyHeight(_foreman.PlaceOf(ForemanPart.Door).Y), 0);
    }

    [Theory]
    [InlineData(ForemanAttack.LeftSlam)]
    [InlineData(ForemanAttack.RightSlam)]
    public void TheKnuckleHangsWhereItCanBeHit(ForemanAttack attack)
    {
        RunUntil(() => _foreman.State == ForemanState.Announcing && _foreman.Attack == attack && _foreman.AnnounceProgress > 0.5);
        var pose = ForemanPose.Of(_foreman);
        var (fist, other) = attack == ForemanAttack.LeftSlam ? (pose.LeftFist, pose.RightFist) : (pose.RightFist, pose.LeftFist);
        var middle = _foreman.PlaceOf(ForemanPart.Face) with { Y = 0 };
        Assert.Equal(0, Vector3.Distance(_foreman.PlaceOf(ForemanPart.Knuckle), middle + fist), 3);
        Assert.True(other.Y < 1.5f);
    }

    [Fact]
    public void TheFireBurnsWhereItCanBeHitInEveryPose()
    {
        Hurt(Foreman.MaximumHealth * 0.7f);
        Assert.Equal(1, ForemanPose.Of(_foreman).Door);
        var states = new System.Collections.Generic.HashSet<ForemanState>();
        var leaned = 0;
        for (var step = 0; step < 3600; step++)
        {
            _foreman.Step(Step, Step, true);
            if (step == 1800)
            {
                RunUntil(() => _foreman is { IsAnnouncingSlam: true, AnnounceProgress: > 0.5 });
                _foreman.Hit(ForemanPart.Knuckle, new Blow { Damage = 9 });
            }

            states.Add(_foreman.State);
            leaned += _foreman.Lean > 0.99f ? 1 : 0;
            var door = _foreman.PlaceOf(ForemanPart.Door);
            Assert.InRange(Fire().Y - door.Y, -0.06f, 0.06f);
            Assert.InRange(Fire().X, -0.45f, 0.45f);
        }

        Assert.True(leaned > 100);
        Assert.Contains(ForemanState.Stunned, states);
        Assert.Contains(ForemanState.Throwing, states);
    }

    [Fact]
    public void HeStrikesOnlyWhenHisFistCameDown()
    {
        RunUntil(() => _foreman is { IsAnnouncingSlam: true, AnnounceProgress: > 0.5 });
        RunUntil(() => _foreman.State == ForemanState.Resting);
        Assert.Equal(24, ForemanPose.Of(_foreman).Lean);
        RunUntil(() => _foreman is { IsAnnouncingSlam: true, AnnounceProgress: > 0.5 });
        _foreman.Hit(ForemanPart.Knuckle, new Blow { Damage = 9 });
        Assert.Equal(ForemanState.Stunned, _foreman.State);
        RunUntil(() => _foreman.State == ForemanState.Resting);
        for (var step = 0; _foreman.State == ForemanState.Resting; step++)
        {
            var pose = ForemanPose.Of(_foreman);
            Assert.True(pose is { Lean: <= 14, LeftFist.Z: < 1, RightFist.Z: < 1 }, $"step {step}: he strikes");
            _foreman.Step(Step, Step, true);
        }
    }

    [Fact]
    public void TheDoorIsShutInTheFirstShift()
    {
        RunUntil(() => _foreman.IsFighting);
        Assert.Equal(0, ForemanPose.Of(_foreman).Door);
    }

    [Fact]
    public void ASlamComesDownInFrontOfThePlayer()
    {
        RunUntil(() => _foreman.IsAnnouncingSlam);
        RunUntil(() => _foreman.State == ForemanState.Resting);
        var pose = ForemanPose.Of(_foreman);
        Assert.True(pose is { Lean: > 20, LeftFist: { Y: < 1, Z: > 3 } });
        RunUntil(() => _foreman.StateSeconds > 0.6);
        Assert.True(ForemanPose.Of(_foreman).LeftFist.Z < 1);
    }

    [Fact]
    public void AStunnedBossHangsForwardAndSways()
    {
        RunUntil(() => _foreman is { IsAnnouncingSlam: true, AnnounceProgress: > 0.5 });
        _foreman.Hit(ForemanPart.Knuckle, new Blow { Damage = 9 });
        Assert.Equal(ForemanState.Stunned, _foreman.State);
        var (least, most) = (0f, 0f);
        RunUntil(() =>
        {
            var pose = ForemanPose.Of(_foreman);
            if (_foreman.State == ForemanState.Stunned)
            {
                Assert.True(pose is { Lean: > 15, LeftFist.Y: < 1, RightFist.Y: < 1 });
                (least, most) = (MathF.Min(least, pose.Roll), MathF.Max(most, pose.Roll));
            }

            return _foreman.State != ForemanState.Stunned;
        });
        Assert.True(least < -5 && most > 5);
    }
}
