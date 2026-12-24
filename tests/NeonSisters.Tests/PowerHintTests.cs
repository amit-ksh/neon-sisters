using NeonSisters.Gameplay;
using NeonSisters.UI;
using Xunit;

namespace NeonSisters.Tests;

public class PowerHintTests
{
    private readonly PowerHint _hint = new();

    private bool After(PowerKind ready, double elapsed = 20)
    {
        _hint.Step(ready, elapsed);
        return _hint.IsLarge;
    }

    [Fact]
    public void ItIsLargeFromTheFirstPowerUntilOneIsUsed()
    {
        Assert.False(After(PowerKind.None));
        Assert.True(After(PowerKind.Special));
        Assert.True(After(PowerKind.Ultimate));
        Assert.False(After(PowerKind.None));
        Assert.False(After(PowerKind.Special));
    }

    [Fact]
    public void SpendingAnUltimateDownToASpecialAlsoCountsAsUsed()
    {
        After(PowerKind.Ultimate);
        Assert.False(After(PowerKind.Special));
    }

    [Fact]
    public void InTheFinaleItIsLargeAgainButOnlyWithAPower()
    {
        After(PowerKind.Special);
        After(PowerKind.None);
        Assert.False(After(PowerKind.Special, Tuning.FinaleSeconds - 0.1));
        Assert.True(After(PowerKind.Special, Tuning.FinaleSeconds));
        Assert.False(After(PowerKind.None, Tuning.FinaleSeconds + 1));
    }

    [Fact]
    public void TheNextPlayerSeesItAgain()
    {
        After(PowerKind.Special);
        After(PowerKind.None);
        _hint.Reset();
        Assert.False(_hint.IsLarge);
        Assert.True(After(PowerKind.Special));
    }
}
