using NeonSisters.Gameplay;
using Xunit;
using static NeonSisters.Tests.Arena;

namespace NeonSisters.Tests;

public class ClapperTests
{
    [Fact]
    public void FillsTellsWhenAPowerIsReadyAndStopsAtFull()
    {
        var clapper = new Clapper();
        Assert.Equal(PowerKind.None, clapper.Add(49));
        Assert.Equal(PowerKind.None, clapper.Ready);
        Assert.Equal(PowerKind.Special, clapper.Add(1));
        Assert.Equal(PowerKind.None, clapper.Add(49));
        Assert.Equal(PowerKind.Special, clapper.Ready);
        Assert.Equal(PowerKind.Ultimate, clapper.Add(5));
        Assert.Equal(100f, clapper.Charge);
        Assert.Equal(PowerKind.None, clapper.Add(5));
    }

    [Theory]
    [InlineData(49.9f, PowerKind.None, 49.9f)]
    [InlineData(50f, PowerKind.Special, 0f)]
    [InlineData(99f, PowerKind.Special, 49f)]
    [InlineData(100f, PowerKind.Ultimate, 0f)]
    public void SpendingTakesThePriceOfTheBestPower(float charge, PowerKind expected, float left)
    {
        var clapper = new Clapper();
        clapper.Add(charge);
        Assert.Equal(expected, clapper.Spend());
        Assert.Equal(left, clapper.Charge, 3);
    }

    [Fact]
    public void KillsAndShotsFromTheAirFillIt()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        var enemy = Put(battle, 0.6f, 9);
        Run(battle, 0.2, () => AimAt(enemy.Position));
        Assert.Equal(4f, battle.Clapper.Charge);
        var slag = battle.Lob(Put(battle, 0.6f, 15))!;
        battle.Step(Dt, AimAt(slag.Position));
        Run(battle, 0.2, () => AimAt(slag.Position));
        Assert.Equal(6f, battle.Clapper.Charge);
    }

    [Fact]
    public void WithoutEnoughTheVictorySignOnlyWobbles()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        battle.Clapper.Add(49);
        battle.Step(Dt, VictorySign);
        Assert.Equal(1, Count(battle, BattleEventKind.PowerRefused));
        Assert.Equal(0, Count(battle, BattleEventKind.PowerStarted));
        Assert.Equal(49f, battle.Clapper.Charge);
    }

    [Theory]
    [InlineData(79.9, 0f)]
    [InlineData(80.1, 100f)]
    public void AtEightySecondsEverybodyGetsAnUltimate(double seconds, float expected)
    {
        var battle = new Battle(SisterId.Oda, 1);
        foreach (var _ in battle.Enemies)
        {
            Put(battle, 0, 500);
        }

        var counts = Run(battle, seconds, () => Idle);
        Assert.Equal(expected, battle.Clapper.Charge);
        Assert.Equal(expected > 0 ? 1 : 0, counts[BattleEventKind.FinaleStarted]);
        Assert.Equal(expected > 0 ? 1 : 0, counts[BattleEventKind.ClapperReady]);
    }

    [Fact]
    public void TheFinaleFillsItOnlyOnce()
    {
        var battle = new Battle(SisterId.Oda, 1);
        foreach (var _ in battle.Enemies)
        {
            Put(battle, 0, 500);
        }

        Run(battle, 80.1, () => Idle);
        battle.Step(Dt, VictorySign);
        Run(battle, 6, () => Idle);
        Assert.Equal(0f, battle.Clapper.Charge);
    }
}
