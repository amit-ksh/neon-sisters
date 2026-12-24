using System;
using NeonSisters.Core;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class TutorialGuideTests
{
    private const double Frame = 1 / 60.0;
    private static readonly HandReading Hand = new(true, 0.6f, 0.55f, 0.09f, GestureKind.OpenPalm);
    private static readonly TutorialInput Resting = new(Hand, false, 0.5, 0.5, false, false);
    private static readonly TutorialInput NoHand = new(default, false, 0.5, 0.5, false, false);
    private static readonly TutorialInput Mouse = NoHand with { IsMouse = true };

    private readonly TutorialGuide _guide = new();
    private double _now;
    private int _calibrations;

    /// <summary>Goes on until something is true and returns how long that took.</summary>
    private double Until(Func<bool> isTrue, Func<double, TutorialInput> input, double longest = 20)
    {
        var start = _now;
        while (!isTrue() && _now - start < longest)
        {
            _calibrations += _guide.Step(Frame, input(_now - start)) ? 1 : 0;
            _now += Frame;
        }

        Assert.True(isTrue(), "did not happen");
        return _now - start;
    }

    private void GoTo(TutorialPicture picture) => Until(() => _guide.Picture == picture, _ => Resting);

    [Fact]
    public void AStillHandIsCalibratedAfterEightTenthsOfASecond()
    {
        Assert.Equal(0.8, Until(() => _guide.IsSolved, _ => Resting), 0.04);
        Assert.Equal(1, _calibrations);
        Assert.Equal(ActiveZone.FromHand(Hand.X, Hand.Y, Hand.Size), _guide.Zone);
        Assert.Equal(0.09f, _guide.HandSize);
        Assert.Equal(0.6, Until(() => _guide.Picture == TutorialPicture.CloseFist, _ => Resting), 0.04);
        Assert.Equal(1, _calibrations);
    }

    [Fact]
    public void ARestlessHandIsTakenAsItWasSeenLast()
    {
        Assert.Equal(5, Until(() => _guide.Picture == TutorialPicture.CloseFist, time => Resting with { Hand = Hand with { X = 0.5f + 0.3f * (float)Math.Sin(6 * time) } }), 0.04);
        Assert.Equal(1, _calibrations);
    }

    [Fact]
    public void WithoutAHandThereIsNoCalibration()
    {
        Assert.Equal(5, Until(() => _guide.Picture == TutorialPicture.CloseFist, _ => NoHand), 0.04);
        Assert.Equal(0, _calibrations);
    }

    [Fact]
    public void TheMouseNeedsNoCalibration()
    {
        Assert.Equal(1.4, Until(() => _guide.Picture == TutorialPicture.CloseFist, _ => Mouse), 0.04);
        Assert.Equal(0, _calibrations);
    }

    [Fact]
    public void ARaisedHandIsMeasuredAlsoWhenTheVisitBeganWithAClick()
    {
        // The hand comes up a moment after the click, so the mouse alone would be done first.
        var taken = Until(() => _guide.IsSolved, time => time < 0.3 ? Mouse : Resting with { IsMouse = true });
        Assert.Equal(1.1, taken, 0.05);
        Assert.Equal(1, _calibrations);
        Assert.Equal(0.09f, _guide.HandSize);
    }

    [Fact]
    public void AHandThatIsLostForAMomentIsStillMeasuredAfterAClick()
    {
        var restless = Resting with { IsMouse = true, Hand = Hand with { X = 0.3f } };
        var taken = Until(() => _guide.IsSolved, time => time < 1 ? restless with { Hand = restless.Hand with { X = 0.3f + 0.2f * (float)time } } : time < 1.4 ? Mouse : Resting with { IsMouse = true });
        Assert.Equal(2.2, taken, 0.05);
        Assert.Equal(1, _calibrations);
        // The next visitor may have only a mouse.
        _guide.Reset();
        Assert.Equal(0.8, Until(() => _guide.IsSolved, _ => Mouse), 0.04);
        Assert.Equal(1, _calibrations);
    }

    [Fact]
    public void ALoweredHandDoesNotHoldUpTheMouse()
    {
        Assert.Equal(0.8, Until(() => _guide.IsSolved, _ => Resting with { IsMouse = true, Hand = Hand with { IsLowered = true } }), 0.04);
        Assert.Equal(0, _calibrations);
    }

    [Fact]
    public void TheOutlineFillsWhileTheHandIsStill()
    {
        Until(() => _now >= 0.4, _ => Resting);
        Assert.InRange(_guide.StillProgress, 0.45, 0.55);
    }

    [Fact]
    public void AHandThatIsOnlyRememberedIsNotStill()
    {
        Until(() => _now >= 0.6, _ => Resting);
        Until(() => _now >= 0.85, _ => Resting with { IsHandNew = false });
        Assert.False(_guide.IsSolved);
    }

    [Theory]
    [InlineData(0.38, 0.42, true)]
    [InlineData(0.62, 0.58, true)] // 0.16 picture heights below.
    [InlineData(0.62, 0.60, false)]
    [InlineData(0.471, 0.42, true)] // 0.162 to the side.
    [InlineData(0.48, 0.42, false)]
    [InlineData(0.5, 0.5, false)] // A resting hand points at none.
    public void AFistBurstsTheCanItPointsAt(double x, double y, bool isBurst)
    {
        GoTo(TutorialPicture.CloseFist);
        _guide.Step(Frame, Resting with { AimX = x, AimY = y });
        Assert.False(_guide.IsCanBurst(0) || _guide.IsCanBurst(1));
        _guide.Step(Frame, Resting with { AimX = x, AimY = y, IsShooting = true });
        Assert.Equal(isBurst, _guide.IsCanBurst(x < 0.5 ? 0 : 1));
        Assert.False(_guide.IsCanBurst(x < 0.5 ? 1 : 0));
        Assert.False(_guide.IsSolved);
    }

    [Fact]
    public void BothCansSolveThePicture()
    {
        GoTo(TutorialPicture.CloseFist);
        var taken = Until(() => _guide.IsSolved, time => Resting with { AimX = 0.3 + 0.3 * time, AimY = 0.42, IsShooting = true });
        Assert.InRange(taken, 0.7, 1.0);
        Assert.Equal(0.6, Until(() => _guide.Picture == TutorialPicture.OpenPalm, _ => Resting), 0.04);
    }

    [Fact]
    public void AnOpenPalmStopsTheTomatoWhenItLands()
    {
        GoTo(TutorialPicture.OpenPalm);
        Assert.Equal(2.2, Until(() => _guide.IsSolved, time => Resting with { IsGuarding = time > 2 }), 0.04);
        Assert.Equal(0.6, Until(() => _guide.IsDone, _ => Resting), 0.04);
    }

    [Fact]
    public void AHandThatIsGoneStopsNoTomato()
    {
        GoTo(TutorialPicture.OpenPalm);
        Assert.InRange(Until(() => _guide.IsDone, _ => NoHand with { IsGuarding = true }), 4.9, 5.1);
        Assert.False(_guide.IsSolved);
    }

    [Fact]
    public void TheMouseStopsATomatoWithoutAHand()
    {
        GoTo(TutorialPicture.OpenPalm);
        Assert.Equal(2.2, Until(() => _guide.IsSolved, _ => Mouse with { IsGuarding = true }), 0.04);
    }

    [Fact]
    public void WhoIsLateGetsASecondTomato()
    {
        GoTo(TutorialPicture.OpenPalm);
        // The palm opens just after the first one has landed and closes before the second is thrown.
        Assert.Equal(4.7, Until(() => _guide.IsSolved, time => Resting with { IsGuarding = time is > 2.25 and < 2.4 or > 4 }), 0.06);
        Assert.InRange(Until(() => _guide.IsDone, _ => Resting), 0.2, 0.4);
    }

    [Theory]
    [InlineData("nothing", 15)]
    [InlineData("hand", 7.4)]
    [InlineData("mouse", 7.4)]
    public void ItNeverTakesLongerThanFifteenSeconds(string who, double expected)
    {
        var player = who == "mouse" ? Mouse : who == "hand" ? Resting : NoHand;
        var taken = Until(() => _guide.IsDone, time => player with
        {
            AimX = Math.Sin(3 * time) * 0.2 + 0.5,
            AimY = 0.42,
            IsShooting = who != "nothing" && _guide.Picture == TutorialPicture.CloseFist,
            IsGuarding = who != "nothing" && _guide.Picture == TutorialPicture.OpenPalm
        });
        Assert.InRange(taken, expected - 2.5, Math.Min(expected + 0.6, 15.001));
    }

    [Fact]
    public void TheNextVisitorStartsAnew()
    {
        Until(() => _guide.IsDone, _ => Resting with { AimX = 0.38, AimY = 0.42, IsShooting = true });
        Assert.False(_guide.Step(Frame, Resting));
        _guide.Reset();
        Assert.False(_guide.IsDone || _guide.IsSolved || _guide.IsCanBurst(0));
        Assert.Equal((TutorialPicture.HoldStill, 0.0), (_guide.Picture, _guide.StillProgress));
        Assert.Equal(0.8, Until(() => _guide.IsSolved, _ => Resting), 0.04);
        // No tomato is left in the air from the visitor before.
        GoTo(TutorialPicture.OpenPalm);
        Assert.Equal(0, _guide.TomatoProgress);
        Assert.Equal(2.2, Until(() => _guide.IsSolved, _ => Resting with { IsGuarding = true }), 0.04);
    }
}
