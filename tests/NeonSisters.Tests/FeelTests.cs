using System;
using NeonSisters.Fx;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

/// <summary>Hit-stop, slow motion, shake and the big drawings (docs/ART_STYLE.md section 6).</summary>
public class FeelTests
{
    private const double Frame = 1 / 60.0;
    private readonly TimeFeel _time = new();

    private double FightTime(double seconds)
    {
        var sum = 0.0;
        for (var number = 0; number < Math.Round(seconds / Frame); number++)
        {
            _time.Step(Frame);
            sum += _time.FightSeconds;
        }

        return sum;
    }

    [Fact]
    public void WithoutAHoldTimeRunsAsUsual()
    {
        Assert.Equal(1, FightTime(1), 1e-9);
        Assert.Equal(Frame, _time.PictureSeconds, 1e-9);
    }

    [Theory]
    [InlineData(0.045, 0.045)]
    [InlineData(5, TimeFeel.LongestHold)]
    public void AHoldTakesExactlyItsLengthAndNoMoreThanAllowed(double asked, double taken)
    {
        _time.Hold(asked);
        Assert.Equal(1 - taken, FightTime(1), 1e-9);
    }

    [Fact]
    public void AHoldInSlowMotionLastsItsRealSeconds()
    {
        _time.SlowDown(1.2);
        _time.Hold(0.05);
        Assert.Equal(0.95 * TimeFeel.SlowSpeed, FightTime(1), 1e-9);
    }

    [Fact]
    public void EffectsGoOnDuringAHold()
    {
        _time.Hold(0.05);
        _time.Step(Frame);
        Assert.Equal(0, _time.FightSeconds, 1e-9);
        Assert.Equal(Frame, _time.PictureSeconds, 1e-9);
    }

    [Fact]
    public void ManyBlowsHoldAtMostOnceInSixTenthsOfASecond()
    {
        var sum = 0.0;
        for (var number = 0; number < 360; number++)
        {
            _time.Hold(0.06);
            _time.Step(Frame);
            sum += _time.FightSeconds;
        }

        Assert.InRange(6 - sum, 0.54, 0.601);
    }

    [Fact]
    public void SlowMotionLastsItsRealSecondsAndIsLeftAtTheRightMoment()
    {
        _time.SlowDown(1.2);
        Assert.Equal(1.2 * TimeFeel.SlowSpeed + 0.8, FightTime(2), 1e-9);
        Assert.Equal(0, _time.SlowLeft, 1e-9);
    }

    [Fact]
    public void ARestStopsEverythingAndANewFightStartsFresh()
    {
        _time.SlowDown(1);
        _time.Hold(0.06);
        _time.Rest();
        Assert.Equal(0, _time.PictureSeconds);
        _time.Reset();
        Assert.Equal(1, FightTime(1), 1e-9);
        _time.Hold(0.06);
        _time.Step(Frame);
        Assert.Equal(0, _time.FightSeconds, 1e-9);
    }

    [Fact]
    public void ShakeFallsOffByItselfAndStaysSmall()
    {
        var shake = new Shake();
        shake.Add(0.9);
        shake.Add(0.9);
        Assert.Equal(1, shake.Trauma);
        var largest = 0f;
        for (var number = 0; number < 60; number++)
        {
            shake.Step(Frame);
            var angles = shake.Angles;
            largest = Math.Max(largest, Math.Max(Math.Abs(angles.X), Math.Max(Math.Abs(angles.Y), Math.Abs(angles.Z))));
        }

        Assert.InRange(largest, 0.3f, 1.2f);
        Assert.Equal(0, shake.Trauma);
        Assert.Equal(System.Numerics.Vector3.Zero, shake.Angles);
    }

    [Fact]
    public void TheBigDrawingsAreShortAndAtLeastSixSecondsApart()
    {
        var beat = new BigBeat();
        var shown = 0;
        var starts = 0;
        for (var number = 0; number < 60 * 13; number++)
        {
            starts += beat.Start() ? 1 : 0;
            shown += beat.Drawing > 0 ? 1 : 0;
            beat.Step(Frame);
        }

        Assert.Equal(3, starts);
        Assert.True(shown <= 3 * Math.Ceiling(0.15 * 60));
    }

    [Theory]
    [InlineData(BattleEventKind.PowerStarted, (float)PowerKind.Ultimate, true)]
    [InlineData(BattleEventKind.ForemanDefeated, 0, true)]
    [InlineData(BattleEventKind.PowerStarted, (float)PowerKind.Special, false)]
    [InlineData(BattleEventKind.EnemyKilled, 0, false)]
    public void OnlyUltimatesAndTheEndOfTheBossFillThePicture(BattleEventKind kind, float value, bool expected) =>
        Assert.Equal(expected, Impact.Of(kind, value).IsBiggest);

    [Fact]
    public void EveryHoldIsWithinTheRule()
    {
        foreach (var kind in Enum.GetValues<BattleEventKind>())
        {
            var hold = Impact.Of(kind, 1).HoldSeconds;
            Assert.True(hold is 0 or >= 0.03 and <= TimeFeel.LongestHold, $"{kind}: {hold}");
        }
    }
}
