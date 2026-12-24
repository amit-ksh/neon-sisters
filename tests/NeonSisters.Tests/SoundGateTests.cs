using System.Linq;
using NeonSisters.Audio;
using Xunit;

namespace NeonSisters.Tests;

public class SoundGateTests
{
    [Fact]
    public void ThreeOfAKindThenTheOldestGivesWay()
    {
        var gate = new SoundGate(16);
        var first = gate.Take(Sound.KettleShot, 0, 1);
        var second = gate.Take(Sound.KettleShot, 0.1, 1);
        var third = gate.Take(Sound.KettleShot, 0.2, 1);
        Assert.Equal(3, new[] { first, second, third }.Distinct().Count());
        Assert.Equal(first, gate.Take(Sound.KettleShot, 0.3, 1));
        Assert.Equal(second, gate.Take(Sound.KettleShot, 0.4, 1));
    }

    [Fact]
    public void TwoAtOnceAreOne()
    {
        var gate = new SoundGate(16);
        Assert.True(gate.Take(Sound.KillSmall, 1, 1) >= 0);
        Assert.Equal(-1, gate.Take(Sound.KillSmall, 1.01, 1));
        Assert.True(gate.Take(Sound.HitTin, 1.01, 1) >= 0);
        Assert.True(gate.Take(Sound.KillSmall, 1 + SoundGate.ShortestGap, 1) >= 0);
    }

    [Fact]
    public void AFullPoolLetsTheLeastImportantGo()
    {
        var gate = new SoundGate(3);
        gate.Take(Sound.PlayerHurt, 0, 5);
        var tin = gate.Take(Sound.HitTin, 0, 5);
        var shot = gate.Take(Sound.KettleShot, 0, 5);
        Assert.Equal(tin, gate.Take(Sound.Telegraph, 1, 5));
        Assert.Equal(-1, gate.Take(Sound.HitArmour, 1, 5));
        Assert.Equal(shot, gate.Take(Sound.GuardPerfect, 1, 5));
        Assert.Equal(-1, gate.Take(Sound.KettleShot, 1, 5));
    }

    [Fact]
    public void AmongEqualsTheOneThatEndsFirstGoes()
    {
        var gate = new SoundGate(2);
        gate.Take(Sound.HitTin, 0, 9);
        var shorter = gate.Take(Sound.HitArmour, 0, 3);
        Assert.Equal(shorter, gate.Take(Sound.EnemyThrow, 1, 3));
    }

    [Fact]
    public void APlayerIsFreeWhenItsSoundIsOver()
    {
        var gate = new SoundGate(1);
        gate.Take(Sound.GuardPerfect, 0, 1);
        Assert.Equal(-1, gate.Take(Sound.HitTin, 0.9, 1));
        Assert.Equal(0, gate.Take(Sound.HitTin, 1, 1));
    }
}
