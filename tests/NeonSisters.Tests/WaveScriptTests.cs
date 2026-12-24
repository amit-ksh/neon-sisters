using System;
using System.Collections.Generic;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class WaveScriptTests
{
    private const double Dt = Tuning.StepSeconds;
    private static readonly WaveScript Level = WaveScript.NightRoad;

    /// <summary>The level without extra pails.</summary>
    private static readonly WaveScript TableOnly = Level with { Crowds = Array.ConvertAll(Level.Crowds, crowd => crowd with { Least = 0 }) };

    /// <summary>Runs the spawner alone with a number of living enemies of our choice.</summary>
    private static List<(double Second, SpawnOrder Order)> Collect(WaveScript script, double from, double until, Func<double, int> alive)
    {
        var spawner = new WaveSpawner(script);
        var orders = new List<(double, SpawnOrder)>();
        for (var step = (int)Math.Round(from / Dt); step < Math.Round(until / Dt); step++)
        {
            var second = step * Dt;
            spawner.Step(Dt, second, alive(second));
            for (var guard = 0; guard < 30 && spawner.Take(second, alive(second), 3) is { } order; guard++)
            {
                orders.Add((second, order));
            }
        }

        return orders;
    }

    [Theory]
    [InlineData(0, 1, false)]
    [InlineData(26.99, 1, false)]
    [InlineData(27, 1, true)]
    [InlineData(30, 2, false)]
    [InlineData(57, 2, true)]
    [InlineData(60, 3, false)]
    [InlineData(95, 3, false)]
    [InlineData(120, 3, false)]
    public void ThreeBeatsWithARailMoveBetweenThem(double second, int beat, bool isRail)
    {
        var part = Level.PartAt(second);
        Assert.Equal(beat, part.Beat);
        Assert.Equal(isRail, part.IsRail);
    }

    [Theory]
    [InlineData(0, 2, 2)]
    [InlineData(8, 3, 4)]
    [InlineData(30, 4, 5)]
    [InlineData(45, 6, 8)]
    [InlineData(60, 0, 5)] // The Foreman calls his helpers himself.
    public void TheCrowdGrowsWithTheBeats(double second, int least, int most)
    {
        Assert.Equal((least, most), (Level.CrowdAt(second).Least, Level.CrowdAt(second).Most));
        Assert.Equal((least, most), (Level.CrowdAt(second + 7.9).Least, Level.CrowdAt(second + 7.9).Most));
    }

    [Theory]
    [InlineData(0, null)]
    [InlineData(5.99, null)]
    [InlineData(6, 2.6)]
    [InlineData(29, 2.6)]
    [InlineData(30, 2.2)]
    [InlineData(45, 1.8)]
    [InlineData(60, 1.0)]
    [InlineData(77.5, 0.9)]
    [InlineData(95, 0.8)]
    [InlineData(120, 0.8)]
    public void TheAttackGapShrinks(double second, double? expected)
    {
        var gap = Level.GapAt(second);
        Assert.Equal(expected.HasValue, gap.HasValue);
        Assert.Equal(expected ?? 0, gap ?? 0, 9);
    }

    [Theory]
    [InlineData(0, false)] // Nothing to forgive at the start of the session.
    [InlineData(26.9, false)]
    [InlineData(27, true)]
    [InlineData(31.9, true)]
    [InlineData(32.1, false)]
    [InlineData(57, true)]
    [InlineData(61.9, true)]
    [InlineData(62.1, false)]
    public void TheComboRestsFromTheRailMoveUntilTwoSecondsAfterIt(double second, bool expected) =>
        Assert.Equal(expected, Level.IsComboResting(second));

    [Fact]
    public void TheTableIsInOrderAndFitsTheLevel()
    {
        var last = 0.0;
        foreach (var order in Level.Spawns)
        {
            Assert.True(order.Second >= last);
            Assert.InRange(order.Lane, 1, Lanes.Count);
            Assert.False(Level.PartAt(order.Second).IsRail);
            Assert.InRange(order.Distance, order.Kind == EnemyKind.Lamplugger ? 14 : 18, order.Kind == EnemyKind.Lamplugger ? 20 : 26);
            last = order.Second;
        }

        Assert.Equal(18 + 24, Level.Spawns.Length);
        Assert.Equal(EnemyKind.Lamplugger, Array.Find(Level.Spawns, order => order.Kind != EnemyKind.Clatterpail).Kind);
        Assert.Equal(31.0, Array.Find(Level.Spawns, order => order.Kind == EnemyKind.Carboy).Second);
        Assert.Equal(36.0, Array.Find(Level.Spawns, order => order.Kind == EnemyKind.Boilerback).Second);
    }

    /// <summary>The table of docs/GDD.md section 8, written down a second time: P pail, L lamplugger, C carboy, B boilerback, metres, lane.</summary>
    [Theory]
    [InlineData(1.0, "P22/3")]
    [InlineData(2.5, "P22/2")]
    [InlineData(4.5, "P24/4")]
    [InlineData(6.0, "P24/2")]
    [InlineData(7.5, "P26/1 P26/4")]
    [InlineData(9.0, "L18/3")]
    [InlineData(11.0, "P26/2 P26/3")]
    [InlineData(14.0, "P26/1 P26/5")]
    [InlineData(16.0, "L16/4")]
    [InlineData(18.0, "P26/2 P26/3 P26/4")]
    [InlineData(21.0, "P26/1 P26/4")]
    [InlineData(22.5, "L18/2")]
    [InlineData(30.5, "P24/2 P24/5")]
    [InlineData(31.0, "C24/3 P26/4")]
    [InlineData(34.0, "L17/2")]
    [InlineData(36.0, "B18/3")]
    [InlineData(38.0, "P26/1 P26/4")]
    [InlineData(40.0, "C24/4 P24/3")]
    [InlineData(42.0, "L15/5")]
    [InlineData(44.0, "P26/1 P26/3 P26/5")]
    [InlineData(47.0, "B18/2 L18/4")]
    [InlineData(49.0, "C24/3 P26/2 P26/4")]
    [InlineData(51.0, "P26/1 P26/3 P26/5")]
    [InlineData(53.0, "C22/4 P22/5")]
    public void TheTableIsTheOneOfTheDesign(double second, string expected)
    {
        var orders = Array.FindAll(Level.Spawns, order => Math.Abs(order.Second - second) < 1e-6);
        Assert.Equal(expected, string.Join(' ', Array.ConvertAll(orders, order => $"{Letter(order.Kind)}{order.Distance}/{order.Lane}")));

        static char Letter(EnemyKind kind) => kind == EnemyKind.Clatterpail ? 'P' : kind.ToString()[0];
    }

    [Fact]
    public void EverybodyComesOnTimeWhileThereIsRoom()
    {
        var orders = Collect(TableOnly, 0, 95, _ => 1);
        Assert.Equal(Level.Spawns.Length, orders.Count);
        for (var index = 0; index < orders.Count; index++)
        {
            Assert.Equal(Level.Spawns[index], orders[index].Order);
            Assert.InRange(orders[index].Second - Level.Spawns[index].Second, -1e-9, Dt + 1e-9);
        }
    }

    [Fact]
    public void WhoDoesNotFitInWaitsForRoom()
    {
        // The street is full until second 10. By then seven of the table are waiting.
        var orders = Collect(TableOnly, 0, 10.9, second => second < 10 ? 4 : 1);
        Assert.Equal(7, orders.Count);
        Assert.All(orders, item => Assert.InRange(item.Second, 10, 10 + 2 * Dt));
        Assert.Equal(Level.Spawns[0], orders[0].Order);
        Assert.Equal(EnemyKind.Lamplugger, orders[6].Order.Kind);
    }

    [Fact]
    public void WhoIsStillWaitingAtTheEndOfTheBeatNeverComes()
    {
        var orders = Collect(TableOnly, 0, 31.5, second => second < 30 ? 9 : 1);
        Assert.Equal(4, orders.Count);
        Assert.All(orders, item => Assert.InRange(item.Second, 30.5, 31.1));
    }

    [Fact]
    public void NobodyComesDuringARailMove() =>
        Assert.Empty(Collect(Level with { Spawns = [new SpawnOrder(28, EnemyKind.Carboy, 24, 3)] }, 27, 30, _ => 0));

    [Fact]
    public void AnExtraPailComesWhenTheCrowdWasTooSmallForHalfASecond()
    {
        var script = Level with { Spawns = [] };
        Assert.Empty(Collect(script, 0, 0.5 - 2 * Dt, _ => 0));
        Assert.Equal(2, Collect(script, 0, 1 + 3 * Dt, _ => 0).Count);
        // Two are enough until second 8 but not after it, so the waiting starts there.
        var (second, order) = Assert.Single(Collect(script, 5, 8.6, _ => 2));
        Assert.InRange(second, 8.5 - 2 * Dt, 8.5);
        Assert.Equal(new SpawnOrder(second, EnemyKind.Clatterpail, 22, 3), order);
        Assert.Empty(Collect(script, 8, 20, _ => 3));
        Assert.Empty(Collect(script, 60, 95, _ => 0));
    }

    [Fact]
    public void TheTimeOnTheRailDoesNotCountAsEmpty()
    {
        var orders = Collect(Level with { Spawns = [] }, 26, 30.9, _ => 0);
        Assert.InRange(Assert.Single(orders).Second, 30.5 - 2 * Dt, 30.5);
    }

    [Theory]
    [InlineData(25.4, true)]
    [InlineData(25.6, false)] // Only 1.4 s of the beat are left.
    public void ThereIsNoExtraPailWhenTheBeatIsNearlyOver(double emptyUntil, bool comes)
    {
        var orders = Collect(Level with { Spawns = [] }, emptyUntil - 0.5, emptyUntil + Dt, _ => 0);
        Assert.Equal(comes ? 1 : 0, orders.Count);
    }
}
