using System;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class PalmRaiseDetectorTests
{
    private const double Frame = 1 / 100.0;
    private static readonly HandReading Palm = new(true, 0.4f, 0.5f, 0.08f, GestureKind.OpenPalm, 10f);

    private readonly PalmRaiseDetector _detector = new();

    /// <summary>Returns the time until a raised palm was noticed, or null.</summary>
    private double? Show(double seconds, Func<double, HandReading> hand)
    {
        for (var frame = 1; frame <= Math.Round(seconds / Frame); frame++)
        {
            if (_detector.Update(hand(frame * Frame), Frame))
            {
                return frame * Frame;
            }
        }

        return null;
    }

    private double? Show(double seconds, HandReading hand) => Show(seconds, _ => hand);

    [Fact]
    public void ARaisedPalmStartsAVisitAfterEightTenths()
    {
        Show(1, default(HandReading));
        Assert.Equal(0.8, Show(2, Palm)!.Value, 1.5 * Frame);
        Assert.Equal(Palm, _detector.Palm);
    }

    [Fact]
    public void ThePalmOfTheLastPlayerDoesNot()
    {
        Assert.Null(Show(30, Palm));
        // Missed by the tracker for a moment, but never lowered.
        Show(0.45, default(HandReading));
        Assert.Null(Show(30, Palm));
        Show(0.55, default(HandReading));
        Assert.NotNull(Show(2, Palm));
    }

    [Theory]
    [InlineData(39, 0.5, 0.08, true)]
    [InlineData(41, 0.5, 0.08, false)] // Tilted: crossed or hanging arms.
    [InlineData(10, 0.74, 0.08, true)]
    [InlineData(10, 0.76, 0.08, false)] // Too low.
    [InlineData(10, 0.5, 0.051, true)]
    [InlineData(10, 0.5, 0.049, false)] // Too far away.
    public void OnlyAPalmHeldUpInFrontOfTheCameraCounts(double tilt, double y, double size, bool starts)
    {
        Show(1, default(HandReading));
        var hand = Palm with { TiltDegrees = (float)tilt, Y = (float)y, Size = (float)size };
        Assert.Equal(starts, Show(3, hand).HasValue);
    }

    [Theory]
    [InlineData(GestureKind.ClosedFist)]
    [InlineData(GestureKind.Victory)]
    [InlineData(GestureKind.None)]
    public void OtherShapesDoNotCount(GestureKind shape)
    {
        Show(1, default(HandReading));
        Assert.Null(Show(3, Palm with { Shape = shape }));
    }

    [Theory]
    [InlineData(0.05, true)]
    [InlineData(0.10, false)]
    public void AWavingOrPassingHandDoesNotCount(double heightsPerSecond, bool starts)
    {
        Show(1, default(HandReading));
        Assert.Equal(starts, Show(3, time => Palm with { Y = (float)(0.3 + heightsPerSecond * time) }).HasValue);
    }

    [Theory]
    [InlineData(0.10, 0.9)]
    [InlineData(0.20, 1.6)]
    public void AShortGapDoesNotStartOver(double gap, double expected)
    {
        Show(1, default(HandReading));
        var noticed = Show(5, time => time > 0.6 && time <= 0.6 + gap ? default : Palm);
        Assert.Equal(expected, noticed!.Value, 2.5 * Frame);
        Assert.Equal(1, _detector.Progress);
    }

    [Fact]
    public void AfterAResetThePalmMustGoFirst()
    {
        Show(1, default(HandReading));
        Assert.NotNull(Show(2, Palm));
        _detector.Reset();
        Assert.Equal(0, _detector.Progress);
        Assert.Null(Show(5, Palm));
    }

    /// <summary>0.06 picture heights to any side. A picture is wider than high, so sideways it is less of its width.</summary>
    [Theory]
    [InlineData(0.055, 0, true)]
    [InlineData(0.065, 0, false)]
    [InlineData(0, 0.055, true)]
    [InlineData(0, 0.065, false)]
    public void ThePalmMayDriftALittle(double aside, double up, bool counts)
    {
        Show(1, default(HandReading));
        Show(0.6, Palm);
        var moved = Palm with { X = Palm.X + (float)(aside / HandGeometry.PictureAspect), Y = Palm.Y - (float)up };
        Assert.Equal(counts, Show(0.25, moved).HasValue);
    }

    [Theory]
    [InlineData(0.13, true)]
    [InlineData(0.18, false)]
    public void AGapOfFifteenHundredthsIsForgiven(double gap, bool counts)
    {
        Show(1, default(HandReading));
        Show(0.6, Palm);
        Show(gap, default(HandReading));
        Assert.Equal(counts, Show(0.25, Palm).HasValue);
    }

    [Fact]
    public void AResetForgetsThatNobodyWasThere()
    {
        Show(0.4, default(HandReading));
        _detector.Reset();
        Show(0.2, default(HandReading));
        Assert.Null(Show(3, Palm));
    }

    [Fact]
    public void AHandThatCameUpSinceNeedsNoClearPicture()
    {
        for (var frame = 0; frame < 79; frame++)
        {
            Assert.False(_detector.Update(Palm, Frame, cameUp: true));
        }

        _detector.Update(Palm, Frame, cameUp: true);
        Assert.True(_detector.Update(Palm, Frame, cameUp: true));
    }

    [Fact]
    public void TheCalibrationIsWhereThePalmEnds()
    {
        Show(1, default(HandReading));
        var end = Palm with { Y = 0.46f };
        Assert.NotNull(Show(2, time => time < 0.3 ? Palm : end));
        Assert.Equal(end, _detector.Palm);
    }
}
