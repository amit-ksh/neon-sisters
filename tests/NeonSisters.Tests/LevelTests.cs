using System;
using System.Collections.Generic;
using System.Numerics;
using NeonSisters.Gameplay;
using Xunit;
using static NeonSisters.Tests.Arena;

namespace NeonSisters.Tests;

/// <summary>The level from start to end: beats, rail moves, and the promises that no attack may break.</summary>
public class LevelTests
{
    /// <summary>The three beats without anybody in them.</summary>
    private static readonly WaveScript Deserted = WaveScript.NightRoad with
    {
        Spawns = [],
        Crowds = Array.ConvertAll(WaveScript.NightRoad.Crowds, crowd => crowd with { Least = 0 })
    };

    /// <summary>One event and the second in which it came.</summary>
    private readonly record struct Entry(double Second, BattleEvent Item);

    private static List<Entry> Record(Battle battle, double until, Func<Battle, BattleInput> player)
    {
        var entries = new List<Entry>();
        while (battle.Outcome == SessionOutcome.Running && battle.Elapsed < until - Dt / 2)
        {
            battle.Step(Dt, player(battle));
            foreach (var item in battle.Events)
            {
                entries.Add(new Entry(battle.Elapsed, item));
            }
        }

        return entries;
    }

    private static BattleInput Stand(Battle battle) => Idle;

    /// <summary>Uses every means against the nearest enemy, but looks away for most of the time.</summary>
    /// <param name="battle">The fight.</param>
    /// <param name="awake">Share of the time in which it does something.</param>
    private static BattleInput Fight(Battle battle, double awake)
    {
        Enemy? nearest = null;
        foreach (var enemy in battle.Enemies)
        {
            if (enemy.IsFighting && (nearest == null || enemy.Distance < nearest.Distance))
            {
                nearest = enemy;
            }
        }

        var way = battle.Elapsed % 3 / 3;
        var input = nearest == null || way >= awake ? Idle : AimAt(nearest.Position);
        return input with { SpecialPressed = battle.Clapper.Charge >= 100, GuardHeld = way > 1 - awake };
    }

    [Fact]
    public void BeatsAndRailMovesComeAtTheirTimes()
    {
        var parts = Record(new Battle(SisterId.Oda, 1, Deserted), 95, Stand)
            .FindAll(entry => entry.Item.Kind is BattleEventKind.BeatStarted or BattleEventKind.RailStarted);
        Assert.Equal(
            [(BattleEventKind.BeatStarted, 1f), (BattleEventKind.RailStarted, 1f), (BattleEventKind.BeatStarted, 2f),
             (BattleEventKind.RailStarted, 2f), (BattleEventKind.BeatStarted, 3f)],
            parts.ConvertAll(entry => (entry.Item.Kind, entry.Item.Value)));
        double[] times = [0, 27, 30, 57, 60];
        for (var index = 0; index < times.Length; index++)
        {
            Assert.InRange(parts[index].Second - times[index], -1e-6, Dt + 1e-6);
        }
    }

    [Fact]
    public void ARailMoveSendsEverybodyAwayAndGivesAPipBack()
    {
        var battle = new Battle(SisterId.Tansy, 1, Deserted);
        Run(battle, 26.0, () => Idle);
        battle.Vitals.Hurt(2, true);
        var pail = battle.Spawn(EnemyKind.Clatterpail, 2, 20)!;
        var lamp = battle.Spawn(EnemyKind.Lamplugger, 4, 16)!;
        battle.Lob(lamp);
        Run(battle, 0.9, () => Idle);
        Assert.False(battle.IsOnRail);
        var counts = Run(battle, 0.2, () => Idle);
        Assert.True(battle.IsOnRail);
        Assert.Equal(1, battle.Beat);
        Assert.Equal(2, counts[BattleEventKind.EnemyRetreated]);
        Assert.Equal(1, counts[BattleEventKind.SlagCleared]);
        Assert.Equal(1, counts[BattleEventKind.PipReturned]);
        Assert.Equal(4, battle.Vitals.Pips);
        Assert.Equal(0, battle.EnemiesAlive);
        Assert.Equal(EnemyState.Retreat, pail.State);
        var before = pail.Distance;

        // Nobody can hit them any more, and they give no points.
        counts = Run(battle, 0.6, () => AimAt(pail.Position));
        Assert.Equal(0, counts[BattleEventKind.EnemyHit]);
        Assert.Equal(before + 0.6f * 14, pail.Distance, 1);
        Assert.Equal(0, battle.Score.Score);
        Run(battle, 1.0, () => Idle);
        Assert.False(pail.IsActive);
        Assert.False(lamp.IsActive);
        Run(battle, 1.4, () => Idle);
        Assert.Equal(2, battle.Beat);
        Assert.False(battle.IsOnRail);
        Assert.Equal(0, battle.EnemiesAlive);
    }

    [Fact]
    public void WithFullHealthARailMoveGivesNothingBack()
    {
        var counts = Run(new Battle(SisterId.Tansy, 1, Deserted), 28, () => Idle);
        Assert.Equal(1, counts[BattleEventKind.RailStarted]);
        Assert.Equal(0, counts[BattleEventKind.PipReturned]);
    }

    [Fact]
    public void TheComboTimerStandsStillOnTheRail()
    {
        var battle = new Battle(SisterId.Tansy, 1, Deserted);
        Run(battle, 26, () => Idle);
        battle.Score.AwardCombo(100);
        // One second until the rail, five without the timer, and the other three after that.
        Assert.Equal(0, Run(battle, 8.9, () => Idle)[BattleEventKind.ComboLost]);
        Assert.Equal(1, battle.Score.Combo);
        Assert.Equal(1, Run(battle, 0.2, () => Idle)[BattleEventKind.ComboLost]);
        Assert.Equal(0, battle.Score.Combo);
    }

    [Fact]
    public void NobodyAttacksBeforeSecondSix()
    {
        var battle = new Battle(SisterId.Tansy, 1, Deserted);
        battle.Spawn(EnemyKind.Clatterpail, 2, Tuning.FrontLine);
        battle.Spawn(EnemyKind.Clatterpail, 4, Tuning.FrontLine);
        var entries = Record(battle, 9, Stand).FindAll(entry => entry.Item.Kind == BattleEventKind.TelegraphStarted);
        Assert.Equal(2, entries.Count);
        Assert.InRange(entries[0].Second, 6 - 1e-6, 6.05);
        Assert.InRange(entries[1].Second - entries[0].Second, 2.6 - 1e-6, 2.65);
    }

    [Fact]
    public void TheFirstTwoPailsComeWithinASecond()
    {
        // An extra one, because the street is empty, and then the first of the table.
        var spawns = Record(new Battle(SisterId.Tansy, 1), 2.4, Stand).FindAll(entry => entry.Item.Kind == BattleEventKind.EnemySpawned);
        Assert.Equal(2, spawns.Count);
        Assert.InRange(spawns[0].Second, 0.5 - 1e-6, 0.55);
        Assert.InRange(spawns[1].Second, 1 - 1e-6, 1.05);
    }

    [Theory]
    [InlineData(false, 2.6)]
    [InlineData(true, 2.6 * 0.88)]
    public void WhoWasNotHitForTwentySecondsIsAttackedMoreOften(bool isUnhurt, double gap)
    {
        var level = WaveScript.EmptyStreet with { Paces = [new AttackPace(21, 2.6)] };
        var battle = new Battle(SisterId.Tansy, 1, level);
        Run(battle, 20.5, () => Idle);
        if (!isUnhurt)
        {
            // One of five pips: too little for mercy.
            battle.Vitals.Hurt(1, true);
        }

        battle.Spawn(EnemyKind.Clatterpail, 2, Tuning.FrontLine);
        battle.Spawn(EnemyKind.Clatterpail, 4, Tuning.FrontLine);
        // The palm keeps the first hit away, which would end the pride.
        var starts = Record(battle, 24, fight => fight.Elapsed > 21.5 ? PalmUp : Idle).FindAll(entry => entry.Item.Kind == BattleEventKind.TelegraphStarted);
        Assert.InRange(starts[1].Second - starts[0].Second, gap - 1e-6, gap + 2 * Dt);
    }

    [Fact]
    public void MidnightDoesNotKeepOldMachinesInTheNextBeat()
    {
        var battle = new Battle(SisterId.Oda, 1, Deserted);
        Run(battle, 26.5, () => Idle);
        var boiler = battle.Spawn(EnemyKind.Boilerback, 3, 18)!;
        battle.Clapper.Add(100);
        battle.Step(Dt, VictorySign);
        Run(battle, 0.5, () => Idle);
        Assert.Equal(EnemyState.Retreat, boiler.State);
        var before = boiler.Distance;
        Run(battle, 0.5, () => Idle);
        Assert.Equal(before + 0.5f * 14, boiler.Distance, 1);
        Run(battle, 1.1, () => Idle);
        Assert.True(battle.IsMidnight);
        Assert.False(boiler.IsActive);
    }

    [Fact]
    public void ExtraPailsComeInOnEveryLane()
    {
        var lanes = new HashSet<int>();
        for (var seed = 1; seed <= 30; seed++)
        {
            var battle = new Battle(SisterId.Tansy, seed, WaveScript.NightRoad with { Spawns = [] });
            Record(battle, 0.8, Stand);
            lanes.Add(Assert.Single(battle.Enemies.ToArray(), enemy => enemy.IsActive).Lane);
        }

        Assert.Equal(Lanes.Count, lanes.Count);
    }

    /// <summary>Every kind of machine comes in every second, and nothing but the spacing rules holds them back.</summary>
    private static WaveScript Rush()
    {
        var spawns = new List<SpawnOrder>();
        for (var second = 0; second < 90; second++)
        {
            var kind = (EnemyKind)(second % 4);
            spawns.Add(new SpawnOrder(second, kind, kind == EnemyKind.Lamplugger ? 16 : kind == EnemyKind.Boilerback ? 9 : 14, second % Lanes.Count + 1));
        }

        return WaveScript.EmptyStreet with { Spawns = spawns.ToArray(), Crowds = [new CrowdSize(0, 0, 12)] };
    }

    [Theory]
    [InlineData(SisterId.Tansy, 0)]
    [InlineData(SisterId.Oda, 0)]
    [InlineData(SisterId.Tansy, 0.2)]
    [InlineData(SisterId.Oda, 0.2)]
    public void EvenInARushAttacksAreAnnouncedInFullAndHitsNeverCrowd(SisterId sister, double awake)
    {
        var attacks = new int[Enum.GetValues<EnemyKind>().Length];
        for (var seed = 1; seed <= 10; seed++)
        {
            var battle = new Battle(sister, seed, Rush());
            var announced = new Dictionary<int, double>();
            var lastLanding = double.NegativeInfinity;
            while (battle.Outcome == SessionOutcome.Running)
            {
                battle.Step(Dt, Fight(battle, awake));
                CheckAnnouncements(battle);
                foreach (var item in battle.Events)
                {
                    switch (item.Kind)
                    {
                        case BattleEventKind.TelegraphStarted:
                            announced[item.EnemySlot] = battle.Elapsed;
                            break;
                        case BattleEventKind.EnemyAttacked or BattleEventKind.SlagLobbed:
                            var stats = EnemyStats.For(item.EnemyKind);
                            Assert.True(stats.TelegraphSeconds >= 1.0);
                            Assert.True(battle.Elapsed - announced[item.EnemySlot] >= stats.TelegraphSeconds - 1e-6);
                            attacks[(int)item.EnemyKind]++;
                            break;
                    }

                    if (item.Kind is BattleEventKind.EnemyAttacked or BattleEventKind.SlagLanded)
                    {
                        Assert.True(battle.Elapsed - lastLanding >= 0.6 - 1e-6, $"{battle.Elapsed - lastLanding} s at {battle.Elapsed}");
                        lastLanding = battle.Elapsed;
                    }
                }
            }
        }

        // The rules above mean nothing if nobody attacks.
        Assert.All(attacks, count => Assert.True(count >= 10, string.Join(" ", attacks)));
    }

    /// <summary>At most two at a time, each at its place, and a runner with its feet on the ground.</summary>
    private static void CheckAnnouncements(Battle battle)
    {
        var telegraphs = 0;
        foreach (var enemy in battle.Enemies)
        {
            if (enemy.State != EnemyState.Telegraph)
            {
                continue;
            }

            telegraphs++;
            Assert.Equal(enemy.StopDistance, enemy.Distance, 2);
            if (enemy.Stats.IsRunner)
            {
                Assert.Equal(enemy.Stats.CentreHeight, enemy.Position.Y, 2);
            }
        }

        Assert.InRange(telegraphs, 0, AttackDirector.MaximumTelegraphs);
    }

    [Theory]
    [InlineData(SisterId.Tansy, 0)]
    [InlineData(SisterId.Oda, 0)]
    [InlineData(SisterId.Tansy, 0.1)]
    [InlineData(SisterId.Oda, 0.1)]
    public void InTheLevelTheAttackGapsHoldAndNobodyAttacksOnTheRail(SisterId sister, double awake)
    {
        var level = WaveScript.NightRoad;
        var starts = 0;
        for (var seed = 1; seed <= 10; seed++)
        {
            var battle = new Battle(sister, seed);
            var last = double.NegativeInfinity;
            while (battle.Outcome == SessionOutcome.Running)
            {
                // A hit in the very step that decides changes mercy and pride, so the smaller of both gaps counts.
                var before = Gap(battle, Dt);
                battle.Step(Dt, Fight(battle, awake));
                CheckAnnouncements(battle);
                foreach (var item in battle.Events)
                {
                    if (item.Kind is BattleEventKind.EnemyAttacked or BattleEventKind.SlagLanded or BattleEventKind.TelegraphStarted)
                    {
                        Assert.False(battle.IsOnRail);
                        Assert.True(battle.Elapsed >= 6 - 1e-6);
                    }

                    if (item.Kind == BattleEventKind.TelegraphStarted)
                    {
                        starts++;
                        Assert.True(battle.Elapsed - last >= Math.Min(before, Gap(battle, 0)) - 1e-6, $"{battle.Elapsed - last} s at {battle.Elapsed}");
                        last = battle.Elapsed;
                    }
                }
            }
        }

        Assert.True(starts >= 80, $"{starts}");

        double Gap(Battle battle, double later) =>
            AttackDirector.Adjust(level.GapAt(battle.Elapsed + later), battle.Vitals.Pips, battle.Vitals.SecondsUnhurt + later) ?? 0;
    }

    [Fact]
    public void MachinesNeverStandInOneAnother()
    {
        for (var seed = 1; seed <= 10; seed++)
        {
            var battle = new Battle(SisterId.Tansy, seed);
            while (battle.Outcome == SessionOutcome.Running)
            {
                battle.Step(Dt, Idle);
                foreach (var one in battle.Enemies)
                {
                    foreach (var other in battle.Enemies)
                    {
                        if (one.Slot < other.Slot && IsStanding(one) && IsStanding(other))
                        {
                            var room = Vector3.Distance(one.Position, other.Position);
                            Assert.True(room > 0.7f, $"{room} m at {battle.Elapsed} s, seed {seed}");
                        }
                    }
                }
            }
        }

        static bool IsStanding(Enemy enemy) => enemy.State is EnemyState.Ready or EnemyState.Telegraph or EnemyState.Recover;
    }
}
