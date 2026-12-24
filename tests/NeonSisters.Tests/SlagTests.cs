using System;
using System.Numerics;
using NeonSisters.Gameplay;
using Xunit;
using static NeonSisters.Tests.Arena;

namespace NeonSisters.Tests;

public class SlagTests
{
    private readonly Battle _battle = EmptyStreet(SisterId.Tansy);

    [Fact]
    public void FliesForOnePointFourSecondsAndHurtsOnce()
    {
        var slag = _battle.Lob(Put(_battle, 3, 16))!;
        var counts = Run(_battle, 1.35, () => Idle);
        Assert.Equal(0, counts[BattleEventKind.PlayerHurt]);
        Assert.True(slag.IsIncoming);
        counts = Run(_battle, 0.1, () => Idle);
        Assert.Equal(1, counts[BattleEventKind.PlayerHurt]);
        Assert.False(slag.IsActive);
        Assert.Equal(4, _battle.Vitals.Pips);
    }

    [Theory]
    [InlineData(SisterId.Tansy, 0.83f, true)] // 0.25 m of its own plus 0.60 m of help.
    [InlineData(SisterId.Tansy, 0.87f, false)]
    [InlineData(SisterId.Oda, 1.5f, true)]
    [InlineData(SisterId.Oda, 1.6f, false)]
    public void CanBeShotDownForAHundredPoints(SisterId sister, float miss, bool isHit)
    {
        var battle = EmptyStreet(sister);
        var owner = Put(battle, 0, 30);
        var slag = battle.Lob(owner)!;
        owner.Enter(EnemyState.Inactive);
        Run(battle, 0.5, () => Idle);
        // It stands still for the shot, so the distance to the aim is exact.
        BattleInput Aim()
        {
            var toward = Vector3.Normalize(slag.Position - Eye);
            var side = Vector3.Normalize(Vector3.Cross(toward, Vector3.UnitY));
            var target = AimRay.Toward(Eye, slag.Position + side * miss);
            return new BattleInput(target, true, false, false);
        }

        var counts = Run(battle, sister == SisterId.Oda ? 0.12 : Dt, Aim);
        Assert.Equal(isHit ? 1 : 0, counts[BattleEventKind.SlagShotDown]);
        Assert.Equal(isHit ? 100 : 0, battle.Score.Score);
        Assert.Equal(isHit ? 1 : 0, battle.Score.Combo);
        Assert.Equal(0, battle.Score.Kills);
    }

    [Fact]
    public void ARivetStopsAtTheFirstThingInLine()
    {
        var enemy = Put(_battle, 0, 16, health: 50);
        var slag = _battle.Lob(enemy)!;
        Run(_battle, 0.4, () => Idle);
        enemy.Position = AimRay.Toward(Eye, slag.Position).At(20);
        _battle.Step(Dt, AimAt(slag.Position));
        Assert.False(slag.IsActive);
        Assert.Equal(50f, enemy.Health);
        slag = _battle.Lob(enemy)!;
        enemy.Position = AimRay.Toward(Eye, slag.Position).At(4);
        Run(_battle, 0.2, () => AimAt(enemy.Position));
        Assert.True(slag.IsIncoming);
        Assert.True(enemy.Health < 50f);
    }

    [Fact]
    public void ABlockTakesItOutOfTheAir()
    {
        var slag = _battle.Lob(Put(_battle, 3, 16))!;
        var counts = Run(_battle, 1.5, () => PalmUp);
        Assert.Equal(1, counts[BattleEventKind.GuardBlocked]);
        Assert.Equal(0, counts[BattleEventKind.SlagReturned]);
        Assert.False(slag.IsActive);
        Assert.Equal(Tuning.MaximumPips, _battle.Vitals.Pips);
    }

    [Fact]
    public void APerfectGuardSendsItBackToItsOwner()
    {
        var owner = Put(_battle, 3, 16, health: 50, armour: 6);
        var other = Put(_battle, -3, 9, health: 50);
        var slag = _battle.Lob(owner)!;
        Run(_battle, 1.2, () => Idle);
        var counts = Run(_battle, 0.3, () => PalmUp);
        Assert.Equal(1, counts[BattleEventKind.GuardPerfect]);
        Assert.Equal(1, counts[BattleEventKind.SlagReturned]);
        Assert.Equal(ProjectileState.Returning, slag.State);
        // On its way back nobody can shoot it down.
        _battle.Step(Dt, AimAt(slag.Position));
        Assert.Equal(ProjectileState.Returning, slag.State);
        Run(_battle, 0.45, () => Idle);
        Assert.False(slag.IsActive);
        Assert.Equal(46f, owner.Health);
        Assert.Equal(6f, owner.Armour);
        Assert.Equal(50f, other.Health);
        Assert.Equal(3, _battle.Guard.Charges);
        Assert.Equal(150, _battle.Score.Score);
    }

    [Fact]
    public void WithoutItsOwnerItHitsNobody()
    {
        var owner = Put(_battle, 3, 16, health: 1);
        _battle.Lob(owner);
        Run(_battle, 1.2, () => Idle);
        owner.Enter(EnemyState.Inactive);
        // Somebody else gets the slot of the fallen owner.
        var other = Put(_battle, 3, 16, health: 50);
        Assert.Same(owner, other);
        Run(_battle, 1.0, () => PalmUp);
        Assert.Equal(50f, other.Health);
    }

    [Fact]
    public void WithoutItsOwnerItFliesBackWhereItCameFrom()
    {
        var owner = Put(_battle, 3, 16, health: 1);
        var slag = _battle.Lob(owner)!;
        Run(_battle, 1.2, () => Idle);
        owner.Enter(EnemyState.Inactive);
        Put(_battle, -4, 9, health: 50);
        var nearest = float.PositiveInfinity;
        for (var step = 0; step < 60; step++)
        {
            _battle.Step(Dt, PalmUp);
            nearest = Math.Min(nearest, Vector3.Distance(slag.Position, new Vector3(3, 0.45f, -16)));
        }

        Assert.InRange(nearest, 0, 0.1f);
    }

    [Fact]
    public void MovesInAHighArchTowardTheSister()
    {
        var owner = Put(_battle, 3, 16);
        var slag = _battle.Lob(owner)!;
        Assert.Equal(owner.Position, slag.Position);
        Run(_battle, 0.7, () => Idle);
        Assert.Equal(0.5, slag.Progress, 1);
        Assert.True(slag.Position.Y > owner.Position.Y + 1.5f);
        Run(_battle, 0.68, () => Idle);
        Assert.InRange(Vector3.Distance(slag.Position, new Vector3(-1.0f, 1.2f, -3.2f)), 0, 0.4f);
    }

    [Fact]
    public void MidnightSlowsItToo()
    {
        var battle = EmptyStreet(SisterId.Oda);
        battle.Clapper.Add(100);
        var slag = battle.Lob(Put(battle, 3, 16))!;
        battle.Step(Dt, VictorySign);
        Run(battle, 2.0, () => Idle);
        Assert.Equal(0.7 / 1.4, slag.Progress, 1);
    }

    [Fact]
    public void AFullSkyRefusesMoreInsteadOfCrashing()
    {
        var owner = Put(_battle, 3, 16);
        for (var number = 0; number < Tuning.MaximumProjectiles; number++)
        {
            Assert.NotNull(_battle.Lob(owner));
        }

        Assert.Null(_battle.Lob(owner));
    }
}
