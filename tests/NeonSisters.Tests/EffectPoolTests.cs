using System;
using System.Numerics;
using NeonSisters.Fx;
using Xunit;

namespace NeonSisters.Tests;

public class EffectPoolTests
{
    private readonly EffectPool _pool = new();

    private static Effect Burst(float size = 1, float distance = 10, double age = 0) => new()
    {
        Drawing = Drawing.Burst, Place = new Vector3(0, 2.2f, -distance), Size = size, Age = age
    };

    private int Visible()
    {
        var count = 0;
        foreach (ref readonly var effect in _pool.Running)
        {
            count += effect.IsVisible ? 1 : 0;
        }

        return count;
    }

    [Fact]
    public void AnEffectIsSeenAtOnceAndEndsAfterItsLastDrawing()
    {
        Assert.Equal(0, Visible());
        _pool.Add(Burst());
        Assert.Equal(1, Visible());
        _pool.Step(Drawing.Burst.Seconds - 0.01);
        Assert.Equal(1, Visible());
        _pool.Step(0.02);
        Assert.Equal(0, Visible());
    }

    [Fact]
    public void ALaterEffectWaitsForItsTurn()
    {
        _pool.Add(Burst(age: -0.2));
        Assert.Equal(0, Visible());
        _pool.Step(0.25);
        Assert.Equal(1, Visible());
    }

    [Fact]
    public void NothingMovesWhileTheFightIsPaused()
    {
        _pool.Add(Burst() with { Velocity = Vector3.UnitY });
        _pool.Step(0);
        Assert.Equal(0, _pool.Running[0].Cell - Drawing.Burst.First);
        Assert.Equal(2.2f, _pool.Running[0].Place.Y);
    }

    [Theory]
    [InlineData(2f)]
    [InlineData(6f)]
    [InlineData(20f)]
    public void NoEffectCoversAQuarterOfThePicture(float distance)
    {
        _pool.Add(Burst(50, distance) with { Growth = 30 });
        _pool.Hold(Burst(50, distance));
        _pool.Step(0.1);
        _pool.Hold(Burst(50, distance));
        // 50 degrees high, 16 to 9 wide. The drawing is at most a disc in its cell.
        var picture = MathF.Pow(2 * distance * MathF.Tan(25 * MathF.PI / 180), 2) * 16 / 9;
        Assert.True(MathF.PI * MathF.Pow(_pool.Running[0].Size, 2) < picture / 4);
        Assert.True(MathF.PI * MathF.Pow(_pool.Held[0].Size, 2) < picture / 4);
    }

    [Fact]
    public void ALumpOfSlagBeforeTheSisterIsNoFlashByItself()
    {
        _pool.Hold(Burst(1, 3) with { Drawing = Drawing.Slag });
        Assert.Equal(3 * EffectPool.LargestSlagShare, _pool.Held[0].Size, 3);
    }

    [Fact]
    public void WhatIsHeldUpIsGoneInTheNextFrame()
    {
        _pool.Hold(Burst());
        Assert.Equal(1, _pool.Held.Length);
        _pool.Step(0.01);
        Assert.Equal(0, _pool.Held.Length);
    }

    [Fact]
    public void AFullPoolGivesUpTheOldestAndNeverFails()
    {
        for (var number = 0; number < EffectPool.Capacity + 5; number++)
        {
            _pool.Add(Burst(1 + number * 0.001f));
        }

        for (var number = 0; number < EffectPool.HeldCapacity + 5; number++)
        {
            _pool.Hold(Burst());
        }

        Assert.Equal(EffectPool.Capacity, Visible());
        Assert.Equal(EffectPool.HeldCapacity, _pool.Held.Length);
        Assert.Equal(1 + EffectPool.Capacity * 0.001f, _pool.Running[0].Size, 0.0001f);
        _pool.Clear();
        Assert.Equal(0, Visible());
        Assert.Equal(0, _pool.Held.Length);
    }

    [Fact]
    public void DrawingsFollowOneAnotherAndEndlessOnesStartAgain()
    {
        Assert.Equal(Drawing.Smoke.First, Drawing.Smoke.CellAt(0));
        Assert.Equal(Drawing.Smoke.First + 7, Drawing.Smoke.CellAt(99));
        Assert.Equal(Drawing.Danger.First + 1, Drawing.Danger.CellAt(5 / Drawing.Danger.PerSecond));
    }

    [Fact]
    public void ScrapFliesBouncesAndIsGoneWithoutSinkingIntoTheStreet()
    {
        var pile = new ScrapPile();
        pile.Break(new Vector3(0, 1, -6), 6, Vector3.One);
        var highest = 0f;
        for (var step = 0; step < 120; step++)
        {
            pile.Step(1 / 60.0, 0);
            foreach (ref readonly var scrap in pile.Scraps)
            {
                highest = Math.Max(highest, scrap.Place.Y);
                Assert.True(scrap.Place.Y >= 0);
                Assert.False(scrap.IsVisible && step > 95, "Still there after 1.6 s.");
            }
        }

        Assert.InRange(highest, 1.3f, 4f);
    }

    [Fact]
    public void AtMostTwoBigEffectsStartInASecondAndMoreAreSmall()
    {
        var big = 0;
        for (var number = 0; number < 20; number++)
        {
            _pool.Add(Burst(2));
            big += _pool.Running[number].Size > EffectPool.QuietShare * 10 ? 1 : 0;
            _pool.Step(0.15);
        }

        // Three seconds: two in each.
        Assert.InRange(big, 5, 6);
    }

    [Fact]
    public void WhatStartsTogetherIsOneFlash()
    {
        for (var number = 0; number < 8; number++)
        {
            _pool.Add(Burst(2, 10, -0.01 * number));
            Assert.Equal(2, _pool.Running[number].Size);
        }
    }

    [Fact]
    public void AfterAFullPictureOnlySmallOnesFollowTheNextOne()
    {
        _pool.Flashes.Spend();
        _pool.Step(0.2);
        _pool.Add(Burst(2));
        _pool.Step(0.2);
        _pool.Add(Burst(2));
        Assert.Equal(2, _pool.Running[0].Size);
        Assert.Equal(EffectPool.QuietShare * 10, _pool.Running[1].Size, 3);
        _pool.Step(1);
        _pool.Add(Burst(2));
        Assert.Equal(2, _pool.Running[2].Size);
    }

    [Fact]
    public void SparksAndSootDoNotCount()
    {
        for (var number = 0; number < 10; number++)
        {
            _pool.Add(Burst(0.5f));
            _pool.Add(Burst(2) with { Paint = EffectPaint.Soot });
            _pool.Step(0.15);
        }

        _pool.Add(Burst(2));
        Assert.Equal(2, _pool.Running[20].Size);
    }
}
