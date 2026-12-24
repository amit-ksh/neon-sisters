using System.Collections.Generic;
using System.Linq;
using NeonSisters.Core;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class AttractShowTests
{
    private const double Frame = 1 / 60.0;

    [Fact]
    public void TheSistersTakeTurnsEveryTwentyFiveSeconds()
    {
        var show = new AttractShow();
        show.Restart();
        var clips = new List<(double Second, SisterId Sister, double StartsAt)> { (0, show.Sister, show.StartsAt) };
        for (var frame = 1; frame <= 60 * 151; frame++)
        {
            if (show.Step(Frame, false))
            {
                clips.Add((frame * Frame, show.Sister, show.StartsAt));
            }
        }

        Assert.Equal(7, clips.Count);
        for (var clip = 1; clip < clips.Count; clip++)
        {
            Assert.Equal(25, clips[clip].Second - clips[clip - 1].Second, 0.03);
            Assert.NotEqual(clips[clip - 1].Sister, clips[clip].Sister);
        }

        // In six clips both sisters are seen in all three beats.
        Assert.Equal(6, clips.Take(6).Select(clip => (clip.Sister, clip.StartsAt)).Distinct().Count());
        Assert.All(clips, clip => Assert.InRange(clip.StartsAt, 0, Tuning.PlaySeconds - AttractShow.ClipSeconds));
    }

    [Fact]
    public void AFightThatIsOverMakesRoomForTheNext()
    {
        var show = new AttractShow();
        show.Restart();
        Assert.False(show.Step(20, false));
        Assert.True(show.Step(Frame, true));
        Assert.Equal(SisterId.Oda, show.Sister);
        Assert.False(show.Step(24.9, false));
        Assert.True(show.Step(0.2, false));
    }
}
