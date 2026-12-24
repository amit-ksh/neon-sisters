using System;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class WeaponTests
{
    private const double Dt = Tuning.StepSeconds;

    /// <summary>Counts the attacks of a weapon with a 0.8 s cycle while a function says when the fist is closed.</summary>
    private static int Attacks(double seconds, Func<double, bool> isHeld)
    {
        var weapon = new Weapon(0.8, 0);
        var count = 0;
        for (var step = 0; step < Math.Round(seconds / Dt); step++)
        {
            weapon.Step(Dt, isHeld(step * Dt));
            count += weapon.Started ? 1 : 0;
        }

        return count;
    }

    [Fact]
    public void TappingFasterThanTheWeaponDoesNotMakeItFaster() => Assert.Equal(5, Attacks(3.95, time => time % 0.07 < 0.035));

    [Theory]
    [InlineData(0.60, 2)]
    [InlineData(0.50, 1)]
    public void APressShortlyBeforeTheWeaponIsReadyCounts(double secondPress, int attacks) =>
        Assert.Equal(attacks, Attacks(2, time => time < 0.05 || (time >= secondPress && time < secondPress + 0.05)));

    [Fact]
    public void OpeningTheFistStopsTheAttacks() => Assert.Equal(2, Attacks(5, time => time < 1.5));

    [Fact]
    public void AnOpenPalmForgetsAnEarlierPress()
    {
        var weapon = new Weapon(0.8, 0);
        var starts = 0;
        for (var step = 0; step < 120; step++)
        {
            var time = step * Dt;
            weapon.Step(Dt, time is < 0.05 or >= 0.60 and < 0.65, time is >= 0.65 and < 1.5);
            starts += weapon.Started ? 1 : 0;
        }

        Assert.Equal(1, starts);
    }

    [Fact]
    public void ReadinessFillsUpBetweenAttacks()
    {
        var weapon = new Weapon(0.8, 0);
        Assert.Equal(1, weapon.Readiness);
        weapon.Step(Dt, true);
        Assert.Equal(0, weapon.Readiness, 6);
        for (var step = 0; step < 24; step++)
        {
            weapon.Step(Dt, false);
        }

        Assert.Equal(0.5, weapon.Readiness, 6);
    }
}
