using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class VitalsTests
{
    [Fact]
    public void NothingHurtsForNineTenthsOfASecondAfterAHit()
    {
        var vitals = new Vitals();
        Assert.Equal(1, vitals.Hurt(1, false));
        Assert.Null(vitals.Hurt(1, false));
        vitals.Step(0.89);
        Assert.Null(vitals.Hurt(1, false));
        vitals.Step(0.02);
        Assert.Equal(2, vitals.Hurt(2, false));
        Assert.Equal(2, vitals.Pips);
    }

    [Theory]
    [InlineData(1, true, 1, 0)]
    [InlineData(2, true, 1, 1)]
    [InlineData(1, false, 0, 1)]
    [InlineData(2, false, 0, 2)]
    public void SafetyNetKeepsTheLastPip(int pips, bool keepsLastPip, int left, int lost)
    {
        var vitals = new Vitals();
        vitals.Hurt(Tuning.MaximumPips - pips, false);
        vitals.Step(1);
        Assert.Equal(lost, vitals.Hurt(2, keepsLastPip));
        Assert.Equal(left, vitals.Pips);
        Assert.True(vitals.IsInvulnerable);
    }

    [Fact]
    public void TheTimeWithoutAHitStartsAgainWithEveryHit()
    {
        var vitals = new Vitals();
        vitals.Step(3);
        vitals.Step(4);
        Assert.Equal(7, vitals.SecondsUnhurt);
        vitals.Hurt(1, false);
        Assert.Equal(0, vitals.SecondsUnhurt);
        // A hit that cannot hurt does not count.
        vitals.Step(0.5);
        vitals.Hurt(1, false);
        Assert.Equal(0.5, vitals.SecondsUnhurt);
    }

    [Fact]
    public void HealingStopsAtFiveAndNeverRaisesTheFallen()
    {
        var vitals = new Vitals();
        vitals.Hurt(1, false);
        vitals.Heal(9);
        Assert.Equal(5, vitals.Pips);
        vitals.Step(1);
        vitals.Hurt(9, false);
        Assert.True(vitals.IsDown);
        vitals.Heal(1);
        Assert.True(vitals.IsDown);
        Assert.Null(vitals.Hurt(1, false));
    }
}
