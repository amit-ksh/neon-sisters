using System;
using System.Collections.Generic;
using System.Numerics;
using NeonSisters.Gameplay;
using Xunit;
using static NeonSisters.Tests.Arena;

namespace NeonSisters.Tests;

/// <summary>What each machine does, one at a time.</summary>
public class NightShiftTests
{
    private readonly Battle _battle = EmptyStreet(SisterId.Tansy);

    private static void RunUntil(Battle battle, Func<bool> isReached, double atMost)
    {
        var start = battle.Elapsed;
        while (!isReached())
        {
            battle.Step(Dt, Idle);
            Assert.True(battle.Elapsed - start < atMost, "It never happened.");
        }
    }

    private static Vector3 InLane(int lane, float distance, float height) => new(Lanes.X(lane, distance), height, -distance);

    [Fact]
    public void ALampFloatsToItsSpotAndThrowsSlagFromThere()
    {
        var heights = new HashSet<float>();
        for (var seed = 1; seed <= 20; seed++)
        {
            var battle = EmptyStreet(SisterId.Tansy, seed);
            var lamp = battle.Spawn(EnemyKind.Lamplugger, 4, 16)!;
            Assert.True(lamp.Distance > 20);
            RunUntil(battle, () => lamp.State == EnemyState.Telegraph, 2);
            Assert.Equal(16f, lamp.Distance, 3);
            Assert.InRange(lamp.Position.Y, 2.6f, 4.2f);
            Assert.InRange(lamp.Position.X, Lanes.X(4, 16) - 0.5f, Lanes.X(4, 16) + 0.5f);
            heights.Add(lamp.Position.Y);
            var counts = Run(battle, 1.0, () => Idle);
            Assert.Equal(1, counts[BattleEventKind.SlagLobbed]);
            Assert.Equal(0, counts[BattleEventKind.EnemyAttacked]);
            counts = Run(battle, 1.35, () => Idle);
            Assert.Equal(0, counts[BattleEventKind.PlayerHurt]);
            counts = Run(battle, 0.1, () => Idle);
            Assert.Equal(1, counts[BattleEventKind.SlagLanded]);
            Assert.Equal(1, counts[BattleEventKind.PlayerHurt]);
            Assert.Equal(Tuning.MaximumPips - 1, battle.Vitals.Pips);
        }

        Assert.True(heights.Count > 10, "Every lamp has its own height.");
    }

    /// <summary>The director plans with this time, so it must be exact to the step.</summary>
    [Theory]
    [InlineData(EnemyKind.Clatterpail, BattleEventKind.EnemyAttacked, 1.0)]
    [InlineData(EnemyKind.Carboy, BattleEventKind.EnemyAttacked, 1.0)]
    [InlineData(EnemyKind.Boilerback, BattleEventKind.EnemyAttacked, 1.4)]
    [InlineData(EnemyKind.Lamplugger, BattleEventKind.SlagLanded, 2.4)]
    public void AnAttackArrivesExactlyWhenItWasPlanned(EnemyKind kind, BattleEventKind arrival, double seconds)
    {
        var enemy = _battle.Spawn(kind, 3, kind == EnemyKind.Lamplugger ? 16 : Tuning.FrontLine)!;
        Assert.Equal(seconds, enemy.Stats.SecondsToImpact, 9);
        RunUntil(_battle, () => Count(_battle, BattleEventKind.TelegraphStarted) == 1, 2);
        var start = _battle.Elapsed;
        RunUntil(_battle, () => Count(_battle, arrival) == 1, 3);
        Assert.Equal(seconds, _battle.Elapsed - start, 6);
    }

    [Fact]
    public void ALampSwaysWhileItWaitsButStaysAtItsSpot()
    {
        var lamp = _battle.Spawn(EnemyKind.Lamplugger, 3, 18)!;
        RunUntil(_battle, () => lamp.State == EnemyState.Telegraph, 2);
        var least = float.MaxValue;
        var most = float.MinValue;
        for (var step = 0; step < 240; step++)
        {
            _battle.Step(Dt, Idle);
            Assert.Equal(18f, lamp.Distance, 3);
            least = Math.Min(least, lamp.Position.X);
            most = Math.Max(most, lamp.Position.X);
        }

        Assert.InRange(most - least, 0.4f, 0.8f);
    }

    [Fact]
    public void ACarboyThatGetsThroughBurstsOnceAndIsGone()
    {
        var neighbour = Put(_battle, 0.6f, 6.5f, health: 50);
        var carboy = _battle.Spawn(EnemyKind.Carboy, 3, 10)!;
        neighbour.Lane = 1;
        RunUntil(_battle, () => carboy.State == EnemyState.Telegraph, 1.3);
        Assert.InRange(_battle.Elapsed, 1.0, 1.1); // 4 m at 4 m/s.
        Assert.Equal(Tuning.FrontLine, carboy.Distance, 3);
        Assert.Equal(0, Run(_battle, 0.95, () => Idle)[BattleEventKind.PlayerHurt]);
        var counts = Run(_battle, 0.1, () => Idle);
        Assert.Equal(1, counts[BattleEventKind.PlayerHurt]);
        Assert.Equal(1, counts[BattleEventKind.CarboyBurst]);
        Assert.False(carboy.IsActive);
        Assert.Equal(1, _battle.EnemiesAlive);
        Assert.Equal(0, _battle.Score.Score);
        Assert.Equal(0, _battle.Score.Kills);
        Assert.Equal(50f, neighbour.Health);
    }

    [Theory]
    [InlineData(3.84f, true)] // It reaches 3.5 m plus the radius of 0.35 m.
    [InlineData(3.86f, false)]
    public void AShotCarboyHurtsEverybodyAroundIt(float away, bool isHit)
    {
        var carboy = _battle.Spawn(EnemyKind.Carboy, 3, 14)!;
        var neighbour = Put(_battle, 0, 10, health: 50, armour: 6);
        neighbour.Position = carboy.Position + new Vector3(away, 0, 0);
        _battle.Step(Dt, AimAt(carboy.Position));
        Assert.False(carboy.IsActive);
        Assert.Equal(1, Count(_battle, BattleEventKind.CarboyBurst));
        Assert.Equal(isHit ? 44f : 50f, neighbour.Health);
        Assert.Equal(6f, neighbour.Armour);
        Assert.Equal(200, _battle.Score.Score);
        Assert.Equal(6f, _battle.Clapper.Charge);
    }

    [Fact]
    public void CarboysPassItOnAndEveryKillCounts()
    {
        for (var number = 0; number < 5; number++)
        {
            var carboy = _battle.Spawn(EnemyKind.Carboy, 3, 14)!;
            carboy.Position = new Vector3(-6 + 3 * number, 0.7f, -14);
        }

        var pail = Put(_battle, 9, 14);
        _battle.Step(Dt, AimAt(new Vector3(-6, 0.7f, -14)));
        Assert.Equal(6, Count(_battle, BattleEventKind.EnemyKilled));
        Assert.Equal(5, Count(_battle, BattleEventKind.CarboyBurst));
        Assert.False(pail.IsActive);
        Assert.Equal(0, _battle.EnemiesAlive);
        Assert.Equal(6, _battle.Score.Kills);
        // Four at x1, the fifth reaches the next tier.
        Assert.Equal(4 * 200 + 2 * 200 + 2 * 100, _battle.Score.Score);
    }

    [Fact]
    public void ABoilerbackWalksInAndSlamsForTwo()
    {
        var boiler = _battle.Spawn(EnemyKind.Boilerback, 2, 9.6f)!;
        RunUntil(_battle, () => boiler.State == EnemyState.Telegraph, 3);
        Assert.InRange(_battle.Elapsed, 2.0 - 1e-6, 2.1); // 3.6 m at 1.8 m/s.
        Assert.Equal(0, Run(_battle, 1.35, () => Idle)[BattleEventKind.PlayerHurt]);
        Assert.Equal(1, Run(_battle, 0.1, () => Idle)[BattleEventKind.PlayerHurt]);
        Assert.Equal(Tuning.MaximumPips - 2, _battle.Vitals.Pips);
    }

    [Fact]
    public void ArmourTakesMostOfARivetUntilAJarHasBrokenIt()
    {
        var boiler = _battle.Spawn(EnemyKind.Boilerback, 3, 18)!;
        Assert.Equal((10f, 6f), (boiler.Health, boiler.Armour));
        _battle.Step(Dt, AimAt(boiler.Position));
        Assert.Equal((9.75f, 6f), (boiler.Health, boiler.Armour));
        Assert.Equal(1, Count(_battle, BattleEventKind.ArmourHit));
        boiler.Armour = 2;
        boiler.Health = 50;
        var counts = Run(_battle, 1.2, () => AimAt(boiler.Position));
        Assert.Equal(1, counts[BattleEventKind.JarFired]);
        Assert.Equal(1, counts[BattleEventKind.ArmourBroken]);
        Assert.Equal(0f, boiler.Armour);
        _battle.Step(Dt, Idle);
        var before = boiler.Health;
        counts = Run(_battle, 0.2, () => AimAt(boiler.Position));
        Assert.True(counts[BattleEventKind.EnemyHit] > 0);
        Assert.Equal(before - counts[BattleEventKind.EnemyHit], boiler.Health);
        Assert.Equal(0, counts[BattleEventKind.ArmourHit] + counts[BattleEventKind.ArmourBroken]);
    }

    [Theory]
    [InlineData(EnemyKind.Clatterpail, 100, 4f)]
    [InlineData(EnemyKind.Lamplugger, 150, 6f)]
    [InlineData(EnemyKind.Carboy, 200, 6f)]
    [InlineData(EnemyKind.Boilerback, 400, 14f)]
    public void EveryKindPaysItsOwnPrice(EnemyKind kind, int points, float charge)
    {
        var enemy = _battle.Spawn(kind, 3, 15)!;
        enemy.Health = 0.1f;
        _battle.Step(Dt, AimAt(enemy.Position));
        Assert.False(enemy.IsActive);
        Assert.Equal(points, _battle.Score.Score);
        Assert.Equal(charge, _battle.Clapper.Charge);
    }

    [Theory]
    [InlineData(2, 4)]
    [InlineData(4, 2)]
    public void WhoIsBlockedTakesAFreeLaneInsteadOfHidingBehindABoiler(int takenLane, int freeLane)
    {
        var boiler = _battle.Spawn(EnemyKind.Boilerback, 3, 7)!;
        var pail = _battle.Spawn(EnemyKind.Clatterpail, 3, 14)!;
        var other = _battle.Spawn(EnemyKind.Clatterpail, takenLane, 14)!;
        var fastest = 0f;
        RunUntil(_battle, () =>
        {
            fastest = Math.Max(fastest, Math.Abs(pail.Position.X - pail.PreviousPosition.X));
            return pail.State == EnemyState.Ready;
        }, 5);
        Assert.Equal(3, boiler.Lane);
        Assert.Equal(takenLane, other.Lane);
        Assert.Equal(freeLane, pail.Lane);
        Assert.InRange(Vector3.Distance(pail.Position, InLane(freeLane, Tuning.FrontLine, 0.45f)), 0, 0.01f);
        // It walks over and does not jump: 2 lanes a second.
        Assert.InRange(fastest, 0.02f, 0.12f);
    }

    [Fact]
    public void AHeavyOneAttacksBeforeAPailThatHasWaitedLonger()
    {
        var battle = new Battle(SisterId.Tansy, 1, WaveScript.EmptyStreet with { Paces = [new AttackPace(3, 1)] });
        battle.Spawn(EnemyKind.Clatterpail, 1, Tuning.FrontLine);
        Run(battle, 1, () => Idle);
        var boiler = battle.Spawn(EnemyKind.Boilerback, 3, Tuning.FrontLine)!;
        Run(battle, 2.1, () => Idle);
        Assert.Equal(EnemyState.Telegraph, boiler.State);
    }

    [Fact]
    public void LampsHoverBetweenTwoAndAHalfAndFourMetres()
    {
        var (lowest, highest) = (float.MaxValue, 0f);
        for (var seed = 1; seed <= 200; seed++)
        {
            var height = EmptyStreet(SisterId.Tansy, seed).Spawn(EnemyKind.Lamplugger, 3, 16)!.Height;
            (lowest, highest) = (Math.Min(lowest, height), Math.Max(highest, height));
        }

        Assert.InRange(lowest, 2.6f, 2.7f);
        Assert.InRange(highest, 4.1f, 4.2f);
    }

    [Fact]
    public void ALampAboveTheLaneIsNotInTheWay()
    {
        _battle.Spawn(EnemyKind.Lamplugger, 3, 7);
        var pail = _battle.Spawn(EnemyKind.Clatterpail, 3, 14)!;
        RunUntil(_battle, () => pail.State != EnemyState.Approach, 5);
        Assert.Equal(3, pail.Lane);
        Assert.Equal(Tuning.FrontLine, pail.Distance, 3);
    }

    [Fact]
    public void TwoPailsFromTheSamePlacePartWays()
    {
        var first = _battle.Spawn(EnemyKind.Clatterpail, 3, 14)!;
        var second = _battle.Spawn(EnemyKind.Clatterpail, 3, 14)!;
        RunUntil(_battle, () => first.State != EnemyState.Approach && second.State != EnemyState.Approach, 5);
        Assert.Equal(3, first.Lane);
        Assert.Equal(2, second.Lane);
    }

    [Fact]
    public void WithoutAFreeLaneItQueuesAndDoesNotAttackFromBehind()
    {
        for (var lane = 1; lane <= Lanes.Count; lane++)
        {
            _battle.Spawn(EnemyKind.Clatterpail, lane, Tuning.FrontLine);
        }

        var last = _battle.Spawn(EnemyKind.Clatterpail, 3, 12)!;
        var veryLast = _battle.Spawn(EnemyKind.Clatterpail, 3, 14)!;
        for (var step = 0; step < 600; step++)
        {
            _battle.Step(Dt, Idle);
            Assert.Equal(EnemyState.Approach, last.State);
        }

        Assert.Equal(Tuning.FrontLine + 0.9f, last.Distance, 2);
        Assert.Equal(Tuning.FrontLine + 1.8f, veryLast.Distance, 2);
        Assert.Equal(0.45f, last.Position.Y, 2);
        // As soon as somebody falls, it takes the place.
        var first = Array.Find(_battle.Enemies.ToArray(), enemy => enemy.Lane == 5)!;
        first.Health = 0.1f;
        _battle.Step(Dt, AimAt(first.Position));
        Assert.False(first.IsActive);
        RunUntil(_battle, () => last.State != EnemyState.Approach, 2);
        Assert.Equal(5, last.Lane);
        Assert.InRange(Vector3.Distance(last.Position, InLane(5, Tuning.FrontLine, 0.45f)), 0, 0.01f);
    }

    [Fact]
    public void AStunnedPailFallsBackOnItsFeet()
    {
        var battle = EmptyStreet(SisterId.Oda);
        Run(battle, 2.4, () => FireIntoTheAir);
        var pail = battle.Spawn(EnemyKind.Clatterpail, 3, 20)!;
        pail.Health = 500;
        while (pail.State != EnemyState.Stunned)
        {
            battle.Step(Dt, AimAt(pail.Position));
            Assert.True(battle.Elapsed < 4);
        }

        Run(battle, 0.6, () => Idle);
        Assert.Equal(EnemyState.Stunned, pail.State);
        Assert.Equal(0.45f, pail.Position.Y, 2);
    }

    [Fact]
    public void ALampThatWasBlownAwayComesBackToItsSpot()
    {
        var battle = EmptyStreet(SisterId.Oda);
        battle.Clapper.Add(50);
        var lamp = battle.Spawn(EnemyKind.Lamplugger, 3, 15)!;
        lamp.Health = 50;
        RunUntil(battle, () => lamp.State == EnemyState.Telegraph, 2);
        var height = lamp.Position.Y;
        battle.Step(Dt, VictorySign);
        Run(battle, 0.4, () => Idle);
        Assert.True(lamp.Distance > 20);
        Assert.True(lamp.Position.Y > height + 1);
        RunUntil(battle, () => lamp.State == EnemyState.Telegraph, 2);
        Assert.Equal(15f, lamp.Distance, 3);
        Assert.Equal(height, lamp.Position.Y, 3);
    }
}
