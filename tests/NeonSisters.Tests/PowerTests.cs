using System;
using System.Numerics;
using NeonSisters.Gameplay;
using Xunit;
using static NeonSisters.Tests.Arena;

namespace NeonSisters.Tests;

public class PowerTests
{
    private static Battle With(SisterId sister, float charge)
    {
        var battle = EmptyStreet(sister);
        battle.Clapper.Add(charge);
        return battle;
    }

    [Fact]
    public void EveryTenthShotIsAJarThatHitsEverythingAroundIt()
    {
        var battle = EmptyStreet(SisterId.Tansy);
        Run(battle, 1.1, () => FireIntoTheAir);
        // The jar bursts on the front of the target, 0.35 m before its centre. It reaches 2.2 m plus the radius of 0.35 m.
        var target = Put(battle, 0, 12, health: 50, armour: 6);
        var inReach = Put(battle, 2.45f, 12, health: 50);
        var outside = Put(battle, 2.6f, 12, health: 50);
        var counts = Run(battle, 0.1, () => AimAt(target.Position));
        Assert.Equal(1, counts[BattleEventKind.JarFired]);
        Assert.Equal(1, counts[BattleEventKind.JarBurst]);
        Assert.Equal(47f, target.Health);
        Assert.Equal(4f, target.Armour);
        Assert.Equal(47f, inReach.Health);
        Assert.Equal(50f, outside.Health);
    }

    [Fact]
    public void EveryFourthSwingInARowIsAGreatToll()
    {
        var battle = EmptyStreet(SisterId.Oda);
        // The great ring reaches 2.6 m plus the radius of 0.35 m.
        var target = Put(battle, 0, 12, health: 500);
        var inReach = Put(battle, 2.9f, 12, health: 500);
        var outside = Put(battle, 3.0f, 12, health: 500);
        BattleInput Hold() => AimAt(new Vector3(0, 0.45f, -12));
        var counts = Run(battle, 2.45, Hold);
        Assert.Equal(3, counts[BattleEventKind.SwingLanded]);
        Assert.Equal(500f, inReach.Health);
        counts = Run(battle, 0.1, Hold);
        Assert.Equal(1, counts[BattleEventKind.GreatTollLanded]);
        Assert.Equal(480f, target.Health);
        Assert.Equal(495f, inReach.Health);
        Assert.Equal(500f, outside.Health);
        Assert.Equal(EnemyState.Stunned, target.State);
        Assert.Equal(EnemyState.Recover, outside.State);
        // Then the count starts again.
        counts = Run(battle, 3.2, Hold);
        Assert.Equal(3, counts[BattleEventKind.SwingLanded]);
        Assert.Equal(1, counts[BattleEventKind.GreatTollLanded]);
    }

    [Theory]
    [InlineData(1.15, 1)]
    [InlineData(1.25, 0)]
    public void ALongerBreakThanOnePointTwoSecondsEndsTheRow(double betweenSwings, int greatTolls)
    {
        var battle = EmptyStreet(SisterId.Oda);
        var step = 0;
        var perSwing = (int)Math.Round(betweenSwings / Dt);
        var counts = Run(battle, 4 * betweenSwings, () => step++ % perSwing == 0 ? FireIntoTheAir : Idle);
        Assert.Equal(greatTolls, counts[BattleEventKind.GreatTollLanded]);
        Assert.Equal(4 - greatTolls, counts[BattleEventKind.SwingLanded]);
    }

    [Fact]
    public void AStunCancelsTheAttackAndLastsASecond()
    {
        var battle = EmptyStreet(SisterId.Oda);
        Run(battle, 2.0, () => FireIntoTheAir);
        var enemy = battle.Spawn(EnemyKind.Clatterpail, 3, Tuning.FrontLine)!;
        enemy.Health = 500;
        Run(battle, 0.45, () => FireIntoTheAir);
        Assert.Equal(EnemyState.Telegraph, enemy.State);
        Run(battle, 0.1, () => AimAt(enemy.Position));
        Assert.Equal(EnemyState.Stunned, enemy.State);
        Assert.Equal(0, enemy.TelegraphProgress);
        Assert.Equal(0, Run(battle, 0.9, () => Idle)[BattleEventKind.TelegraphStarted]);
        var counts = Run(battle, 1.0, () => Idle);
        Assert.Equal(1, counts[BattleEventKind.TelegraphStarted]);
        Assert.Equal(0, counts[BattleEventKind.EnemyAttacked]);
        Assert.Equal(1, Run(battle, 0.2, () => Idle)[BattleEventKind.PlayerHurt]);
    }

    [Fact]
    public void JarPartyHitsTheSixNearestOneAfterTheOther()
    {
        var battle = With(SisterId.Tansy, 50);
        var enemies = new Enemy[8];
        for (var index = 0; index < 8; index++)
        {
            enemies[index] = Put(battle, 0, 20 - 2 * index, health: 50, armour: 6);
        }

        battle.Step(Dt, VictorySign);
        Assert.Equal(6, Count(battle, BattleEventKind.JarThrown));
        Assert.Equal(0f, battle.Clapper.Charge);
        var counts = Run(battle, 0.3, () => Idle);
        Assert.Equal(0, counts[BattleEventKind.JarBurst]);
        counts = Run(battle, 0.15, () => Idle);
        Assert.Equal(2, counts[BattleEventKind.JarBurst]);
        Run(battle, 0.4, () => Idle);
        for (var index = 0; index < 8; index++)
        {
            Assert.Equal(index < 2 ? 50f : 46f, enemies[index].Health);
            Assert.Equal(index < 2 ? 6f : 4f, enemies[index].Armour);
        }
    }

    [Fact]
    public void WithFewerEnemiesSomeGetMoreJars()
    {
        var battle = With(SisterId.Tansy, 50);
        var near = Put(battle, 0, 8, health: 50);
        var far = Put(battle, 0, 12, health: 50);
        battle.Step(Dt, VictorySign);
        Run(battle, 1, () => Idle);
        Assert.Equal(38f, near.Health);
        Assert.Equal(38f, far.Health);
    }

    [Fact]
    public void AJarWhoseTargetFellTakesTheNextOne()
    {
        var battle = With(SisterId.Tansy, 50);
        var weak = Put(battle, 0, 8, health: 4);
        var strong = Put(battle, 0, 12, health: 50);
        battle.Step(Dt, VictorySign);
        Run(battle, 0.8, () => Idle);
        Assert.False(weak.IsActive);
        Assert.Equal(50f - 5 * 4f, strong.Health);
    }

    [Theory]
    [InlineData(SisterId.Tansy, 50f)]
    [InlineData(SisterId.Oda, 50f)]
    [InlineData(SisterId.Tansy, 100f)]
    [InlineData(SisterId.Oda, 100f)]
    public void PowersInAnEmptyStreetAreHarmless(SisterId sister, float charge)
    {
        var battle = With(sister, charge);
        battle.Step(Dt, VictorySign);
        var counts = Run(battle, 0.9, () => Idle);
        Assert.Equal(sister == SisterId.Tansy && charge < 100 ? 6 : 0, counts[BattleEventKind.JarBurst]);
        Assert.Equal(sister == SisterId.Tansy && charge >= 100 ? 9 : 0, counts[BattleEventKind.RocketBurst]);
    }

    [Fact]
    public void BigTollCracksHurtsThrowsBackAndClearsTheAir()
    {
        var battle = With(SisterId.Oda, 50);
        var weak = Put(battle, 0, 8, health: 3);
        var strong = Put(battle, 0, 25, health: 50, armour: 6);
        var attacker = battle.Spawn(EnemyKind.Clatterpail, 3, Tuning.FrontLine)!;
        attacker.Health = 50;
        Run(battle, 0.5, () => Idle);
        Assert.Equal(EnemyState.Telegraph, attacker.State);
        battle.Lob(strong);
        battle.Step(Dt, VictorySign);
        Assert.Equal(1, Count(battle, BattleEventKind.SlagCleared));
        Assert.False(weak.IsActive);
        Assert.Equal(47f, strong.Health);
        Assert.Equal(0f, strong.Armour);
        Assert.Equal(47f, attacker.Health);
        // 6 m at 18 m/s take a third of a second.
        var counts = Run(battle, 0.3, () => Idle);
        Assert.Equal(EnemyState.ThrownBack, attacker.State);
        Run(battle, Dt, () => Idle);
        Assert.Equal(12f, attacker.Distance, 3);
        Assert.Equal(31f, strong.Distance, 3);
        Assert.Equal(0, counts[BattleEventKind.PlayerHurt]);
        Run(battle, 0.5, () => Idle);
        Assert.InRange(attacker.Distance, 9, 11);
    }

    [Fact]
    public void FireworksHitSomebodyFiftyTimesInFiveSeconds()
    {
        var battle = With(SisterId.Tansy, 100);
        var first = Put(battle, 0, 8, health: 500, armour: 6);
        var second = Put(battle, 0, 12, health: 500);
        battle.Step(Dt, VictorySign);
        var counts = Run(battle, 4.95, () => Idle);
        Assert.True(battle.UltimateLeft > 0);
        Assert.Equal(0, counts[BattleEventKind.PowerEnded]);
        var rest = Run(battle, 0.1, () => Idle);
        Assert.Equal(1, rest[BattleEventKind.PowerEnded]);
        Assert.Equal(50, counts[BattleEventKind.RocketBurst] + rest[BattleEventKind.RocketBurst]);
        Assert.Equal(1000 - 50 * 2f, first.Health + second.Health);
        Assert.InRange(500 - first.Health, 20, 80);
        Assert.Equal(6f, first.Armour);
        Assert.Equal(0, Run(battle, 1, () => Idle)[BattleEventKind.RocketBurst]);
    }

    [Fact]
    public void MidnightSlowsEnemiesAndEverySwingHitsAllOfThem()
    {
        var battle = With(SisterId.Oda, 100);
        var runner = battle.Spawn(EnemyKind.Clatterpail, 1, 26)!;
        runner.Health = 500;
        var aside = Put(battle, -6, 15, health: 500);
        battle.Step(Dt, VictorySign);
        Assert.True(battle.IsMidnight);
        var before = runner.Distance;
        var counts = Run(battle, 2.0, () => FireIntoTheAir);
        Assert.Equal(before - 2 * 5 * 0.35f, runner.Distance, 1);
        Assert.Equal(3, counts[BattleEventKind.SwingLanded]);
        Assert.Equal(485f, aside.Health);
        Assert.Equal(500 - 3 * 2.5f, runner.Health);
        Assert.Equal(1, Run(battle, 3.1, () => Idle)[BattleEventKind.PowerEnded]);
        Assert.False(battle.IsMidnight);
        before = runner.Distance;
        Run(battle, 1.0, () => Idle);
        Assert.Equal(before - 5, runner.Distance, 1);
    }

    /// <summary>The gaps between attacks are told in the time of the enemies. Otherwise they would crowd in a slow world.</summary>
    [Theory]
    [InlineData(false, 3)]
    [InlineData(true, 2)]
    public void MidnightStretchesTheGapsBetweenAttacksToo(bool isMidnight, int attacks)
    {
        var battle = new Battle(SisterId.Oda, 1, WaveScript.EmptyStreet with { Paces = [new AttackPace(0, 1.5)] });
        battle.Clapper.Add(isMidnight ? 100 : 0);
        for (var lane = 1; lane <= 4; lane++)
        {
            battle.Spawn(EnemyKind.Clatterpail, lane, Tuning.FrontLine)!.Health = 500;
        }

        battle.Step(Dt, isMidnight ? VictorySign : Idle);
        Assert.Equal(1, Count(battle, BattleEventKind.TelegraphStarted));
        // 1.5 s of theirs are 4.3 s of ours.
        Assert.Equal(attacks - 1, Run(battle, isMidnight ? 4.5 : 3.2, () => Idle)[BattleEventKind.TelegraphStarted]);
    }

    [Fact]
    public void WhileAnUltimateRunsNoOtherPowerStarts()
    {
        var battle = With(SisterId.Oda, 100);
        battle.Step(Dt, VictorySign);
        battle.Clapper.Add(60);
        battle.Step(Dt, VictorySign);
        Assert.Equal(1, Count(battle, BattleEventKind.PowerRefused));
        Assert.Equal(60f, battle.Clapper.Charge);
        Run(battle, 5, () => Idle);
        battle.Step(Dt, VictorySign);
        Assert.Equal(1, Count(battle, BattleEventKind.PowerStarted));
        Assert.Equal(10f + 4f * Count(battle, BattleEventKind.EnemyKilled), battle.Clapper.Charge);
    }

    [Theory]
    [InlineData(0.96, EnemyState.Stunned)]
    [InlineData(1.00, EnemyState.Approach)]
    public void AGreatTollStunsForExactlyASecond(double later, EnemyState expected)
    {
        var battle = new Battle(SisterId.Oda, 1);
        var enemy = Put(battle, 0, 12, health: 500);
        while (enemy.State != EnemyState.Stunned && battle.Elapsed < 5)
        {
            battle.Step(Dt, AimAt(enemy.Position));
        }

        Run(battle, later, () => Idle);
        Assert.Equal(expected, enemy.State);
    }

    /// <summary>The jar was meant for a machine that fell, and a new one took its slot far behind the others.</summary>
    [Fact]
    public void AJarDoesNotFollowASlotToAStranger()
    {
        var battle = With(SisterId.Tansy, 50);
        var target = Put(battle, 0, 8, health: 1);
        battle.Step(Dt, VictorySign);
        Run(battle, 0.1, () => AimAt(target.Position));
        Assert.False(target.IsActive);
        var stranger = Put(battle, 0, 28, health: 50);
        var near = Put(battle, 0, 12, health: 50);
        Assert.Same(target, stranger);
        Run(battle, 0.8, () => Idle);
        Assert.Equal(50f, stranger.Health);
        Assert.Equal(26f, near.Health);
    }

    [Fact]
    public void AJarAlsoClearsSlagAroundIt()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        Run(battle, 1.1, () => FireIntoTheAir);
        var target = Put(battle, 1.4f, 10, health: 50);
        var slag = battle.Lob(Put(battle, 0, 10, health: 50))!;
        Run(battle, 0.1, () => AimAt(target.Position));
        Assert.False(slag.IsActive);
        Assert.Equal(Tuning.SlagPoints, battle.Score.Score);
    }

    [Fact]
    public void AGreatTollDoesNotStopTheBigToll()
    {
        var battle = With(SisterId.Oda, 50);
        var enemy = Put(battle, 0, 6, health: 500);
        Run(battle, 2.45, () => AimAt(enemy.Position));
        battle.Step(Dt, new BattleInput(AimAt(enemy.Position).Aim, true, false, true));
        Assert.Equal(1, Run(battle, 0.1, () => AimAt(enemy.Position))[BattleEventKind.GreatTollLanded]);
        Run(battle, 0.35, () => Idle);
        Assert.Equal(12f, enemy.Distance, 3);
    }

    /// <summary>A machine that falls while it slides must not leave its push to the next one in the slot.</summary>
    [Fact]
    public void ANewMachineIsNotPushedByAnOldBigToll()
    {
        var battle = With(SisterId.Oda, 50);
        var old = Put(battle, 0, 8, health: 4);
        battle.Step(Dt, VictorySign);
        Assert.Equal(EnemyState.ThrownBack, old.State);
        old.Enter(EnemyState.Inactive);
        var next = Put(battle, 0, 8, health: 500);
        Assert.Same(old, next);
        while (next.State != EnemyState.Stunned && battle.Elapsed < 5)
        {
            battle.Step(Dt, AimAt(new Vector3(0, 0.45f, -8)));
        }

        Assert.Equal(8f, next.Distance, 3);
        Run(battle, 0.3, () => Idle);
        Assert.Equal(8f, next.Distance, 3);
    }

    [Fact]
    public void AHitFlashesNoLongerAtMidnight()
    {
        var battle = With(SisterId.Oda, 100);
        var enemy = Put(battle, 0, 12, health: 500);
        battle.Step(Dt, VictorySign);
        while (enemy.SecondsSinceHit > 1 && battle.Elapsed < 5)
        {
            battle.Step(Dt, AimAt(enemy.Position));
        }

        var before = enemy.SecondsSinceHit;
        Run(battle, 0.1, () => Idle);
        Assert.True(battle.IsMidnight);
        Assert.Equal(0.1, enemy.SecondsSinceHit - before, 3);
    }
}
