using System;
using System.Numerics;
using NeonSisters.Fx;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class BreakageTests
{
    private readonly ScrapPile _pile = new();

    private int Lumps()
    {
        var count = 0;
        foreach (ref readonly var scrap in _pile.Scraps)
        {
            count += scrap.IsVisible ? 1 : 0;
        }

        return count;
    }

    private void Note(BattleEventKind kind, EnemyKind enemy = EnemyKind.Clatterpail) =>
        Breakage.Note(new BattleEvent(kind, new Vector3(0, 1.2f, -8), 0, 0, enemy), _pile);

    [Theory]
    [InlineData(EnemyKind.Clatterpail)]
    [InlineData(EnemyKind.Lamplugger)]
    [InlineData(EnemyKind.Carboy)]
    [InlineData(EnemyKind.Boilerback)]
    public void EveryMachineBreaksIntoFiveToSevenLumps(EnemyKind enemy)
    {
        Note(BattleEventKind.EnemyKilled, enemy);
        Assert.InRange(Lumps(), 5, 7);
    }

    [Fact]
    public void ACarboyThatReachesTheSistersBurstsToo()
    {
        Note(BattleEventKind.CarboyBurst, EnemyKind.Carboy);
        Assert.InRange(Lumps(), 5, 7);
    }

    [Fact]
    public void TheForemanFallsApart()
    {
        Note(BattleEventKind.ForemanDefeated);
        Assert.True(Lumps() >= 20);
    }

    [Theory]
    [InlineData(BattleEventKind.EnemyHit)]
    [InlineData(BattleEventKind.PlayerHurt)]
    [InlineData(BattleEventKind.ShotFired)]
    public void NothingBreaksWithoutAReason(BattleEventKind kind)
    {
        Note(kind);
        Assert.Equal(0, Lumps());
    }

    [Fact]
    public void ScrapFliesBouncesAndIsGoneWithoutSinkingIntoTheStreet()
    {
        Note(BattleEventKind.EnemyKilled);
        var highest = 0f;
        for (var step = 0; step < 120; step++)
        {
            _pile.Step(1 / 60.0, 0);
            foreach (ref readonly var scrap in _pile.Scraps)
            {
                highest = Math.Max(highest, scrap.Place.Y);
                Assert.True(scrap.Place.Y >= 0);
            }
        }

        Assert.True(highest > 1.5f);
        Assert.Equal(0, Lumps());
    }

    [Theory]
    [InlineData(0.3f, 0.5f)]
    [InlineData(1.6f, 1.97f)]
    public void LumpsStayWhereTheyLieOnTheRoadWhileThePlayerRides(float from, float to)
    {
        _pile.Step(0, from);
        Note(BattleEventKind.EnemyKilled);
        const double frame = 1 / 60.0;
        for (var step = 0; step < 48; step++)
        {
            _pile.Step(frame, from);
        }

        var before = _pile.Scraps.ToArray();
        _pile.Step(0, to);
        for (var index = 0; index < before.Length; index++)
        {
            if (!before[index].IsVisible)
            {
                continue;
            }

            var (old, now) = (before[index].Place, _pile.Scraps[index].Place);
            Assert.Equal(RoadRide.Metres(from) - old.Z, RoadRide.Metres(to) - now.Z, 3);
            Assert.Equal(RoadRide.Climb(from) + old.Y, RoadRide.Climb(to) + now.Y, 3);
        }
    }

    [Fact]
    public void LumpsFlyFromTheMachineOnTheRampAndLieOnTheRamp()
    {
        const float beats = 1.7f;
        _pile.Step(0, beats);
        Note(BattleEventKind.EnemyKilled);
        var rise = RoadRide.Rise(beats, 8);
        Assert.True(rise > 1);
        Assert.Equal(1.2f + rise, _pile.Scraps[0].Place.Y, 3);
        for (var step = 0; step < 60; step++)
        {
            _pile.Step(1 / 60.0, beats);
            foreach (ref readonly var scrap in _pile.Scraps)
            {
                Assert.True(!scrap.IsVisible || scrap.Place.Y >= RoadRide.Rise(beats, -scrap.Place.Z));
            }
        }
    }
}
