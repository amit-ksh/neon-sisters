using System;
using NeonSisters.Core;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

/// <summary>Raising a palm in front of the attract screen, through the whole hand chain.</summary>
public class StartVisitTests
{
    private const double Frame = 1 / 60.0;
    private static readonly TestHand Palm = new("Open_Palm");
    private static readonly TestHand[] Nobody = [];

    private readonly HandPipeline _hand = new();
    private readonly PalmRaiseDetector _palm = new();
    private double _now;

    /// <summary>Returns how long it took until a visit started, or null.</summary>
    private double? Show(double seconds, Func<double, TestHand[]> hands)
    {
        var start = _now;
        for (var frame = 0; frame < Math.Round(seconds / Frame); frame++)
        {
            _now += Frame;
            if (frame % 2 == 0)
            {
                _hand.AddPacket(TestHands.FrameAt(_now, hands(_now - start)));
            }

            _hand.Step(Frame);
            if (_palm.Update(_hand.Reading, Frame, _hand.IsReadingNew, _hand.CameUpWhileLooking))
            {
                return _now - start;
            }
        }

        return null;
    }

    private void OpenAttract()
    {
        _hand.LooksForPalm = false;
        _hand.LooksForPalm = true;
        _palm.Reset();
    }

    /// <summary>The reading stays for a quarter of a second after the hand is gone. That time is not proven.</summary>
    [Theory]
    [InlineData(0.55, false)]
    [InlineData(0.75, false)]
    [InlineData(0.90, true)]
    public void ThePalmMustReallyBeThereForEightTenths(double shown, bool starts)
    {
        OpenAttract();
        Show(1, _ => Nobody);
        Assert.Equal(starts, Show(3, time => time < shown ? [Palm] : Nobody).HasValue);
    }

    [Theory]
    [InlineData(0.8)]
    [InlineData(1.0)]
    [InlineData(1.6)]
    public void ANewPalmStartsBesideOneThatRests(double size)
    {
        var old = Palm with { X = 0.3f };
        Show(1, _ => Nobody);
        Show(2, _ => [old]);
        OpenAttract();
        Assert.Null(Show(10, _ => [old]));
        var fresh = Palm with { X = 0.7f, Size = 0.08f * (float)size };
        Assert.InRange(Show(5, _ => [old, fresh])!.Value, 0.8, 1.4);
        Assert.Equal(0.7, _palm.Palm.X, 2);
    }

    /// <summary>The tracker loses the resting hand for a while. It is still the old one.</summary>
    [Fact]
    public void ARestingPalmThatWasMissedForAMomentIsNotNew()
    {
        Show(1, _ => Nobody);
        Show(2, _ => [Palm]);
        OpenAttract();
        Assert.Null(Show(10, time => time is > 3 and < 3.4 ? Nobody : [Palm]));
    }

    /// <summary>A hand settles while it is held up. The aim must fit the place where it ends.</summary>
    [Theory]
    [InlineData(0.055)]
    [InlineData(-0.055)]
    public void TheVisitBeginsWithTheAimInTheMiddle(double drift)
    {
        OpenAttract();
        Show(1, _ => Nobody);
        TestHand Settling(double time) => Palm with { X = 0.5f + (float)(drift / HandGeometry.PictureAspect * Math.Min(1, time / 0.4)) };
        Assert.NotNull(Show(3, time => [Settling(time)]));
        _hand.ApplyCalibration(ActiveZone.FromHand(_palm.Palm.X, _palm.Palm.Y, _palm.Palm.Size), _palm.Palm.Size);
        _hand.LooksForPalm = false;
        _palm.Reset();
        Show(2, _ => [Settling(1)]);
        Assert.InRange(_hand.AimX, 0.5 - SisterPicker.PastMiddle / 2, 0.5 + SisterPicker.PastMiddle / 2);
    }
}
