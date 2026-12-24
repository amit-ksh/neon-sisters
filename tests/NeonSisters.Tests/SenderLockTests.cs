using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class SenderLockTests
{
    [Fact]
    public void ASecondTrackerIsIgnoredWhileTheFirstOneSends()
    {
        var sender = new SenderLock();
        for (var packet = 0; packet < 100; packet++)
        {
            Assert.True(sender.Accepts(50001));
            sender.Update(0.03);
            Assert.False(sender.Accepts(50002));
        }
    }

    [Theory]
    [InlineData(0.95, false)]
    [InlineData(1.05, true)]
    public void ANewTrackerIsHeardOnceTheOldOneIsSilent(double silence, bool isHeard)
    {
        var sender = new SenderLock();
        sender.Accepts(50001);
        sender.Update(silence);
        Assert.Equal(isHeard, sender.Accepts(50002));
        // Now the old one is the second one.
        Assert.Equal(!isHeard, sender.Accepts(50001));
    }
}
