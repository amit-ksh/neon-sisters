using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NeonSisters.Fx;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

/// <summary>The table in docs/ART_STYLE.md section 6: every event has its drawing in the step in which it happens.</summary>
public class BattleEffectsTests
{
    private static readonly Vector3 Muzzle = new(-1.2f, 1.2f, -3.6f);
    private readonly EffectPool _pool = new();
    private readonly ScrapPile _pile = new();
    private readonly BattleEffects _effects;

    public BattleEffectsTests() => _effects = new BattleEffects(_pool, _pile);

    private HashSet<int> Shown()
    {
        var rows = new HashSet<int>();
        foreach (ref readonly var effect in _pool.Running)
        {
            if (effect.IsVisible)
            {
                rows.Add(effect.Drawing.First);
            }
        }

        return rows;
    }

    private int Lumps()
    {
        var count = 0;
        foreach (ref readonly var scrap in _pile.Scraps)
        {
            count += scrap.IsVisible ? 1 : 0;
        }

        return count;
    }

    private void Note(BattleEventKind kind, float value = 1, EnemyKind enemy = EnemyKind.Clatterpail, SisterId sister = SisterId.Tansy) =>
        _effects.Note(new BattleEvent(kind, new Vector3(1, 1, -8), value, 0, enemy), sister, Muzzle);

    public static TheoryData<BattleEventKind, int> Table => new()
    {
        { BattleEventKind.EnemyHit, Drawing.Spark.First },
        { BattleEventKind.EnemyHit, Drawing.Splat.First },
        { BattleEventKind.ForemanHit, Drawing.Spark.First },
        { BattleEventKind.JarBurst, Drawing.Burst.First },
        { BattleEventKind.CarboyBurst, Drawing.Splash.First },
        { BattleEventKind.SwingLanded, Drawing.Ring.First },
        { BattleEventKind.GreatTollLanded, Drawing.Ring.First },
        { BattleEventKind.EnemyKilled, Drawing.Smoke.First },
        { BattleEventKind.EnemyKilled, Drawing.Splat.First },
        { BattleEventKind.RocketBurst, Drawing.Firework.First },
        { BattleEventKind.ArmourBroken, Drawing.Ring.First },
        { BattleEventKind.GuardPerfect, Drawing.Ring.First },
        { BattleEventKind.GuardBroken, Drawing.Splat.First },
        { BattleEventKind.SlagShotDown, Drawing.Burst.First },
        { BattleEventKind.ForemanSlammed, Drawing.Smoke.First },
        { BattleEventKind.KnuckleBroken, Drawing.Burst.First },
        { BattleEventKind.ForemanDefeated, Drawing.Burst.First }
    };

    [Theory]
    [MemberData(nameof(Table))]
    public void EveryEventHasItsDrawingAtOnce(BattleEventKind kind, int drawing)
    {
        Note(kind);
        Assert.Contains(drawing, Shown());
    }

    [Theory]
    [InlineData(EnemyKind.Clatterpail)]
    [InlineData(EnemyKind.Lamplugger)]
    [InlineData(EnemyKind.Carboy)]
    [InlineData(EnemyKind.Boilerback)]
    public void AMachineBreaksIntoFiveToSevenLumps(EnemyKind kind)
    {
        Note(BattleEventKind.EnemyKilled, enemy: kind);
        Assert.InRange(Lumps(), 5, 7);
    }

    [Fact]
    public void ACarboyThrowsGlass()
    {
        Note(BattleEventKind.CarboyBurst, 2);
        Assert.True(Lumps() > 0);
    }

    [Fact]
    public void TheBellMakesTwoOrThreeRingsOneAfterTheOther()
    {
        Note(BattleEventKind.SwingLanded, 1.2f);
        _pool.Step(0.07);
        var rings = 0;
        foreach (ref readonly var effect in _pool.Running)
        {
            rings += effect.IsVisible ? 1 : 0;
        }

        Assert.InRange(rings, 2, 3);
    }

    [Theory]
    [InlineData(BattleEventKind.SwingLanded, 1.3f, -4f, false)]
    [InlineData(BattleEventKind.SwingLanded, 1.3f, -12f, false)]
    [InlineData(BattleEventKind.SwingLanded, 1.3f, -12f, true)]
    [InlineData(BattleEventKind.GreatTollLanded, 2.6f, -4f, false)]
    [InlineData(BattleEventKind.GreatTollLanded, 2.6f, -14f, true)]
    public void TheRingOfTheBellIsAsLargeAsTheBlowReaches(BattleEventKind kind, float reach, float z, bool isBudgetSpent)
    {
        if (isBudgetSpent)
        {
            _pool.Flashes.Spend();
            _pool.Flashes.Step(0.2);
            _pool.Flashes.Spend();
            _pool.Flashes.Step(0.2);
        }

        _effects.Note(new BattleEvent(kind, new Vector3(0, 1, z), reach, 0, EnemyKind.Clatterpail), SisterId.Oda, Vector3.Zero);
        var ring = _pool.Running[0];
        Assert.InRange(ring.Size * BattleEffects.RingRim, 0.99f * reach, 1.01f * reach);
        // Much light on a large part of the picture is a flash.
        var isLarge = ring.Size > EffectPool.LargestHoopShare * Vector3.Distance(ring.Place, _pool.Eye);
        Assert.Equal(isLarge || isBudgetSpent, ring.Paint == EffectPaint.DullBrass);
        Assert.Equal(ring.Paint, _pool.Running[1].Paint);
    }

    [Fact]
    public void OnlyDangerIsPaintedInAlarmRed()
    {
        EffectPaint[] paints =
        [
            EffectPaint.Rivet, EffectPaint.Jam, EffectPaint.Lime, EffectPaint.Brass, EffectPaint.Toll, EffectPaint.DullBrass, EffectPaint.Smoke,
            EffectPaint.Soot, EffectPaint.Steel, EffectPaint.Slag, EffectPaint.Mint, EffectPaint.Cream, .. EffectPaint.Rockets
        ];
        Assert.All(paints.SelectMany(paint => new[] { paint.Body, paint.Core }), colour => Assert.True(ColourDistance.Between(colour, "ff4f3e") >= 15, $"{colour * 255} looks like danger"));
    }

    [Theory]
    [InlineData(SisterId.Oda, true)]
    [InlineData(SisterId.Tansy, false)]
    public void OnlyTheBigTollRunsAlongTheStreet(SisterId sister, bool expected)
    {
        Note(BattleEventKind.PowerStarted, (float)PowerKind.Special, sister: sister);
        Assert.Equal(expected, Shown().Contains(Drawing.Ring.First));
    }

    [Fact]
    public void TheClockOfTheForemanShatters()
    {
        Note(BattleEventKind.ForemanDefeated);
        Assert.True(Lumps() >= 20);
    }

    [Fact]
    public void AnAnnouncedAttackHasARedRingSeenThroughEverything()
    {
        var ring = DangerRing.At(new Vector3(0, 1, -6), 1, 0.4);
        Assert.True(ring.IsVisible);
        Assert.True(ring.IsOnTop);
        Assert.Equal(EffectPaint.Alarm, ring.Paint);
    }

    [Fact]
    public void AWholeFightOfEffectsAllocatesNothing()
    {
        var kinds = Enum.GetValues<BattleEventKind>();
        void Fight()
        {
            for (var round = 0; round < 300; round++)
            {
                foreach (var kind in kinds)
                {
                    Note(kind, 1, (EnemyKind)(round % 4), (SisterId)(round % 2));
                }

                _pool.Step(1 / 60.0);
                _pile.Step(1 / 60.0, 0);
            }
        }

        Fight();
        var before = GC.GetAllocatedBytesForCurrentThread();
        Fight();
        if (GC.GetAllocatedBytesForCurrentThread() != before)
        {
            // The runtime allocates now and then by itself, but not twice.
            before = GC.GetAllocatedBytesForCurrentThread();
            Fight();
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }
}
