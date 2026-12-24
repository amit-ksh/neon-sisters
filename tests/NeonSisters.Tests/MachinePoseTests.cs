using System;
using System.Collections.Generic;
using NeonSisters.Fx;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class MachinePoseTests
{
    private const double LongAgo = 9;

    [Fact]
    public void EveryStateLooksDifferent()
    {
        var walk = MachinePose.Of(EnemyState.Approach, 0.5, 0, LongAgo, 0.5f);
        var tell = MachinePose.Of(EnemyState.Telegraph, 0.5, 0.8, LongAgo, 0);
        var strike = MachinePose.Of(EnemyState.Recover, 0, 0, LongAgo, 0);
        var hurt = MachinePose.Of(EnemyState.Ready, 0, 0, 0.02, 0);
        // It walks in hops, leans back to strike, and strikes forward.
        Assert.True(walk is { Air: > 0.9f, IsAlert: false });
        Assert.True(tell is { Lean: < -10, Open: > 0.8f, IsAlert: true });
        Assert.True(strike is { Lean: > 25, Lunge: > 0.5f, Swing: < -0.9f, IsAlert: true });
        Assert.True(hurt is { Lean: < -10, Squash: < 0.9f, IsAlert: false });
        Assert.True(MachinePose.Of(EnemyState.Retreat, 0.5, 0, LongAgo, 0.5f).IsTurned);
        Assert.True(MachinePose.Of(EnemyState.ThrownBack, 0.1, 0, LongAgo, 0).Lean < -30);
        Assert.NotEqual(MachinePose.Of(EnemyState.Stunned, 0, 0, LongAgo, 0), MachinePose.Of(EnemyState.Stunned, 0.1, 0, LongAgo, 0));
    }

    [Fact]
    public void TheWindUpGrowsUntilTheBlow()
    {
        var before = 1f;
        for (var progress = 0.0; progress <= 1; progress += 0.125)
        {
            var pose = MachinePose.Of(EnemyState.Telegraph, 0, progress, LongAgo, 0);
            Assert.True(pose.Lean <= before);
            before = pose.Lean;
        }

        Assert.InRange(before, -20.1, -19);
    }

    [Fact]
    public void AfterTheBlowItStandsStillAgain()
    {
        Assert.True(MachinePose.Of(EnemyState.Recover, 0.2, 0, LongAgo, 0).IsAlert);
        Assert.Equal(new MachinePose().Lean, MachinePose.Of(EnemyState.Recover, 0.4, 0, LongAgo, 0).Lean);
        Assert.False(MachinePose.Of(EnemyState.Recover, 0.4, 0, LongAgo, 0).IsAlert);
    }

    [Fact]
    public void AMachineShakesMoreAndMoreBeforeTheBlow()
    {
        float Shaken(double progress) =>
            MathF.Abs(MachinePose.Of(EnemyState.Telegraph, 0, progress, LongAgo, 0).Roll - MachinePose.Of(EnemyState.Telegraph, 0.1, progress, LongAgo, 0).Roll);

        Assert.InRange(Shaken(0), 2, 4);
        Assert.InRange(Shaken(0.95), 9, 12);
        Assert.True(MachinePose.Of(EnemyState.Telegraph, 0, 0.95, LongAgo, 0).Lunge < -0.1f);
        Assert.InRange(MathF.Abs(MachinePose.Of(EnemyState.Stunned, 0, 0, LongAgo, 0).Roll - MachinePose.Of(EnemyState.Stunned, 0.1, 0, LongAgo, 0).Roll), 18, 26);
    }

    [Fact]
    public void AHitRocksItToOneSideAndThenToTheOther()
    {
        Assert.True(MachinePose.Of(EnemyState.Ready, 0, 0, 0.02, 0).Roll > 5);
        Assert.True(MachinePose.Of(EnemyState.Ready, 0, 0, 0.12, 0).Roll < -3);
        Assert.Equal(0, MachinePose.Of(EnemyState.Ready, 0, 0, 0.2, 0).Roll);
    }

    [Theory]
    [InlineData(EnemyState.Approach)]
    [InlineData(EnemyState.Retreat)]
    public void AWalkIsMadeOfSingleDrawings(EnemyState state)
    {
        var seen = new HashSet<MachinePose>();
        for (var way = 0f; way < 2; way += 0.01f)
        {
            seen.Add(MachinePose.Of(state, 0, 0, LongAgo, way));
        }

        Assert.InRange(seen.Count, 6, 16);
    }

    [Fact]
    public void FastHitsDoNotFlicker()
    {
        var flash = new HitFlash();
        var (flashes, wasOn) = (0, false);
        for (var frame = 0; frame < 600; frame++)
        {
            // Eight hits a second, as Tansy does it.
            var isOn = flash.Step(1 / 60.0, frame % 7.5 / 60);
            flashes += isOn && !wasOn ? 1 : 0;
            wasOn = isOn;
        }

        Assert.InRange(flashes, 20, 30);
    }

    [Fact]
    public void AHitShowsAtOnceAndOnlyForAMoment()
    {
        var flash = new HitFlash();
        Assert.False(flash.Step(1 / 60.0, 9));
        Assert.True(flash.Step(1 / 60.0, 0));
        Assert.True(flash.Step(0.06, 0.06));
        Assert.False(flash.Step(0.03, 0.09));
        flash.Reset();
        Assert.True(flash.Step(1 / 60.0, 0));
    }
}
