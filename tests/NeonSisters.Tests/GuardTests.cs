using System;
using NeonSisters.Gameplay;
using Xunit;
using static NeonSisters.Tests.Arena;

namespace NeonSisters.Tests;

public class GuardTests
{
    private readonly Guard _guard = new();

    private int Hold(double seconds, bool isOpen = true)
    {
        var returned = 0;
        for (var step = 0; step < Math.Round(seconds / Dt); step++)
        {
            returned += _guard.Step(Dt, isOpen) ? 1 : 0;
        }

        return returned;
    }

    [Fact]
    public void AClosedHandDoesNotGuard()
    {
        Hold(1, isOpen: false);
        Assert.False(_guard.IsUp);
        Assert.Equal(GuardResult.Open, _guard.Take(1));
        Assert.Equal(3, _guard.Charges);
    }

    [Theory]
    [InlineData(1, 2, GuardResult.Blocked)]
    [InlineData(2, 1, GuardResult.Blocked)]
    [InlineData(3, 0, GuardResult.Broken)]
    [InlineData(4, 0, GuardResult.Broken)]
    public void ABlockCostsChargesAndTheLastOneBreaksIt(int cost, int left, GuardResult expected)
    {
        Hold(1);
        Assert.Equal(expected, _guard.Take(cost));
        Assert.Equal(left, _guard.Charges);
        Assert.Equal(left == 0, _guard.IsBroken);
        Assert.Equal(left > 0, _guard.IsUp);
    }

    [Fact]
    public void AHeavyHitTakesTheLastChargeWhenOnlyOneIsLeft()
    {
        Hold(1);
        _guard.Take(2);
        Assert.Equal(GuardResult.Broken, _guard.Take(2));
        Assert.Equal(0, _guard.Charges);
        Assert.Equal(GuardResult.Open, _guard.Take(1));
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChargesComeBackEveryTwoSecondsWhateverTheHandDoes(bool isOpen)
    {
        Hold(1);
        _guard.Take(3);
        Assert.Equal(0, Hold(1.95, isOpen));
        Assert.InRange(_guard.ReturnProgress, 0.96, 0.99);
        Assert.Equal(1, Hold(0.1, isOpen));
        Assert.Equal(1, _guard.Charges);
        Assert.Equal(isOpen, _guard.IsUp);
        Assert.Equal(0, Hold(1.9, isOpen));
        Assert.Equal(1, Hold(0.1, isOpen));
        Assert.Equal(1, Hold(10, isOpen));
        Assert.Equal(3, _guard.Charges);
        Assert.Equal(1, _guard.ReturnProgress);
    }

    [Fact]
    public void EveryBlockStartsTheTwoSecondsAgain()
    {
        Hold(1);
        _guard.Take(1);
        Assert.Equal(0, Hold(1.9));
        _guard.Take(1);
        Assert.Equal(0, Hold(1.9));
        Assert.Equal(1, Hold(0.2));
    }

    [Theory]
    [InlineData(0.39, GuardResult.Perfect)]
    [InlineData(0.40, GuardResult.Perfect)]
    [InlineData(0.417, GuardResult.Blocked)]
    [InlineData(0.45, GuardResult.Blocked)]
    public void AGuardRaisedJustInTimeIsPerfectAndFree(double raisedFor, GuardResult expected)
    {
        Hold(1);
        Hold(0.1, isOpen: false);
        Hold(raisedFor + Dt);
        Assert.Equal(expected, _guard.Take(2));
        Assert.Equal(expected == GuardResult.Perfect ? 3 : 1, _guard.Charges);
    }

    [Fact]
    public void AGuardThatComesBackByItselfIsNotPerfect()
    {
        Hold(1);
        _guard.Take(3);
        Hold(2.05);
        Assert.True(_guard.IsUp);
        Assert.Equal(GuardResult.Broken, _guard.Take(1));
    }

    [Fact]
    public void ABlockedKickDoesNoDamageAndAPerfectOnePays()
    {
        var battle = EmptyStreet(SisterId.Tansy);
        var enemy = battle.Spawn(EnemyKind.Clatterpail, 3, Tuning.FrontLine)!;
        var counts = Run(battle, 1.2, () => PalmUp);
        Assert.Equal(1, counts[BattleEventKind.GuardBlocked]);
        Assert.Equal(0, counts[BattleEventKind.PlayerHurt]);
        Assert.Equal(2, battle.Guard.Charges);
        Assert.Equal(0, battle.Score.Score);

        // The next kick meets a palm that opens 0.3 s before it lands.
        while (enemy.TelegraphProgress < 0.7)
        {
            battle.Step(Dt, Idle);
        }

        for (var kill = 0; kill < 5; kill++)
        {
            battle.Score.AwardCombo(0);
        }

        counts = Run(battle, 0.4, () => PalmUp);
        Assert.Equal(1, counts[BattleEventKind.GuardPerfect]);
        Assert.Equal(2 * Tuning.PerfectGuardPoints, battle.Score.Score);
        Assert.Equal(300, battle.Score.Score);
        Assert.Equal(5, battle.Score.Combo);
        Assert.Equal(8f, battle.Clapper.Charge);
        Assert.Equal(Tuning.MaximumPips, battle.Vitals.Pips);
    }

    [Fact]
    public void WithoutChargesAttacksHurtAgain()
    {
        var battle = EmptyStreet(SisterId.Tansy);
        Run(battle, 0.6, () => PalmUp);
        battle.Guard.Take(3);
        battle.Spawn(EnemyKind.Clatterpail, 3, Tuning.FrontLine);
        var counts = Run(battle, 1.2, () => PalmUp);
        Assert.Equal(1, counts[BattleEventKind.PlayerHurt]);
        Assert.Equal(1, Run(battle, 1, () => PalmUp)[BattleEventKind.GuardReturned]);
    }

    [Theory]
    [InlineData(true, 1, 5)]
    [InlineData(false, 3, 3)]
    public void AHeavyAttackCostsTwo(bool isGuarded, int charges, int pips)
    {
        var battle = new Battle(SisterId.Oda, 1);
        var enemy = battle.Spawn(EnemyKind.Clatterpail, 3, Tuning.FrontLine)!;
        enemy.Stats = enemy.Stats with { AttackPips = 2 };
        var attacks = 0;
        while (attacks == 0 && battle.Elapsed < 15)
        {
            battle.Step(Dt, isGuarded ? PalmUp : Idle);
            attacks = Count(battle, BattleEventKind.EnemyAttacked);
        }

        Assert.Equal(1, attacks);
        Assert.Equal(charges, battle.Guard.Charges);
        Assert.Equal(pips, battle.Vitals.Pips);
    }
}
