using NeonSisters.Core;
using Xunit;

namespace NeonSisters.Tests;

public class KeyHoldTests
{
    private readonly KeyHold _key = new(2);

    private int Hold(double seconds)
    {
        var count = 0;
        for (var frame = 0; frame < seconds * 64; frame++)
        {
            count += _key.Step(1 / 64.0, true) ? 1 : 0;
        }

        return count;
    }

    [Fact]
    public void ItActsOnceAfterItsTime()
    {
        Assert.Equal(0, Hold(1.95));
        Assert.Equal(1, Hold(0.1));
        Assert.Equal(0, Hold(10));
    }

    [Fact]
    public void LettingGoStartsAnew()
    {
        Assert.Equal(0, Hold(1.9));
        Assert.False(_key.Step(0.01, false));
        Assert.Equal(0, Hold(1.9));
        Assert.Equal(1, Hold(0.2));
        _key.Step(0.01, false);
        Assert.Equal(1, Hold(2.1));
    }
}
