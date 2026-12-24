using System;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class HandTracksTests
{
    private readonly HandTracks _tracks = new();

    /// <summary>Places that are further apart than one hand can be taken for another, in picture heights.</summary>
    private static TestHand At(int column, int row) => new("Open_Palm", (0.15 + 0.35 * column) / HandGeometry.PictureAspect, 0.1 + 0.4 * row);

    /// <summary>Eight hands within a tenth of a second: more than are ever visible at once, so all places are used.</summary>
    private void FillAllPlaces()
    {
        _tracks.Match(TestHands.Frame(At(0, 0), At(1, 0), At(2, 0), At(3, 0)), 0, HandTracks.None, HandTracks.None);
        _tracks.Match(TestHands.Frame(At(0, 1), At(1, 1), At(2, 1), At(3, 1)), 0.03, HandTracks.None, HandTracks.None);
    }

    [Fact]
    public void TwoHandsNeverShareATrack()
    {
        FillAllPlaces();
        // The new hand comes first, and the longest unseen track belongs to the other one.
        _tracks.Match(TestHands.Frame(At(1, 2), At(0, 0)), 0.06, HandTracks.None, HandTracks.None);
        Assert.NotEqual(_tracks.OfHand(0), _tracks.OfHand(1));
        Assert.Equal(0, _tracks.OfHand(1));
    }

    [Fact]
    public void NewHandsNeverTakeTheTracksToKeep()
    {
        FillAllPlaces();
        _tracks.Match(TestHands.Frame(At(0, 2), At(1, 2)), 0.06, 0, 1);
        Assert.Equal((2, 3), (_tracks.OfHand(0), _tracks.OfHand(1)));
        Assert.Equal((0.0, 0.0), (_tracks[0].SeenAt, _tracks[1].SeenAt));
    }

    [Theory]
    [InlineData(175, double.PositiveInfinity)]
    [InlineData(0, 2.0)]
    public void AHandKnowsSinceWhenItIsUp(double roll, double upSince)
    {
        _tracks.Match(TestHands.Frame(At(1, 1) with { Roll = roll }), 2, HandTracks.None, HandTracks.None);
        Assert.Equal(upSince, _tracks[0].UpSince);
        for (var packet = 1; packet <= 10; packet++)
        {
            _tracks.Match(TestHands.Frame(At(1, 1)), 2 + packet * 0.03, HandTracks.None, HandTracks.None);
        }

        Assert.Equal(2, _tracks[0].UpSince);
        Assert.False(_tracks[0].IsLowered);
        for (var packet = 11; packet <= 20; packet++)
        {
            _tracks.Match(TestHands.Frame(At(1, 1) with { Roll = 175 }), 2 + packet * 0.03, HandTracks.None, HandTracks.None);
        }

        Assert.Equal(double.PositiveInfinity, _tracks[0].UpSince);
        Assert.True(_tracks[0].IsLowered);
    }

    /// <summary>A hand at the hip, about level: it changes only when it has turned by more than ten degrees.</summary>
    [Theory]
    [InlineData(0, 98, false)]
    [InlineData(0, 102, true)]
    [InlineData(120, 92, true)]
    [InlineData(120, 88, false)]
    public void ALevelHandDoesNotChangeBackAndForth(double from, double to, bool isLowered)
    {
        for (var packet = 0; packet <= 20; packet++)
        {
            _tracks.Match(TestHands.Frame(At(1, 1) with { Roll = packet < 10 ? from : to }), packet * 0.03, HandTracks.None, HandTracks.None);
        }

        Assert.Equal(isLowered, _tracks[0].IsLowered);
    }

    /// <summary>
    /// The tracker loses a hand that is held still and finds it again later. It has not come up in between, unless it is
    /// the player's own, or another one.
    /// </summary>
    [Theory]
    [InlineData(4.9, 0.24, 0.81, false, false)]
    [InlineData(5.1, 0.00, 1.00, false, true)]
    [InlineData(1.0, 0.26, 1.00, false, true)]
    [InlineData(1.0, 0.00, 0.79, false, true)]
    [InlineData(1.0, 0.00, 1.00, true, true)]
    public void AHandThatIsFoundAgainHasNotComeUp(double missing, double heightsAway, double size, bool isPlayers, bool comesUp)
    {
        Hold(At(1, 1), 0, 1);
        var hand = At(1, 1);
        var again = 1 + missing;
        _tracks.ForgetOld(again, isPlayers ? 0 : HandTracks.None);
        _tracks.Match(TestHands.Frame(hand with { Y = hand.Y + heightsAway, Size = hand.Size * size }), again, HandTracks.None, HandTracks.None);
        Assert.Equal(comesUp ? again : 0, _tracks[_tracks.OfHand(0)].UpSince);
    }

    /// <summary>A hand at the hip was lowered when it got lost. A level one that is found there still is.</summary>
    [Theory]
    [InlineData(120, 95, true)]
    [InlineData(0, 95, false)]
    [InlineData(120, 85, false)]
    public void AHandThatIsFoundAgainIsStillLowered(double before, double after, bool isLowered)
    {
        Hold(At(1, 1) with { Roll = before }, 0, 1);
        _tracks.ForgetOld(2, HandTracks.None);
        _tracks.Match(TestHands.Frame(At(1, 1) with { Roll = after }), 2, HandTracks.None, HandTracks.None);
        Assert.Equal(isLowered, _tracks[_tracks.OfHand(0)].IsLowered);
    }

    /// <summary>An arm that went down below the picture comes up again, even at the place where it was seen last.</summary>
    [Theory]
    [InlineData(0.35, 0.00, false)]
    [InlineData(0.35, -0.24, false)]
    [InlineData(0.35, 0.24, false)]
    [InlineData(0.45, 0.00, true)]
    public void AHandThatWasMovingWhenItWasLostComesUp(double heightsPerSecond, double furtherDown, bool comesUp)
    {
        TestHand Moving(double seconds) => At(1, 0) with { Y = 0.2 + heightsPerSecond * seconds };
        for (var packet = 0; packet <= 30; packet++)
        {
            _tracks.Match(TestHands.Frame(Moving(packet / 30.0)), packet / 30.0, HandTracks.None, HandTracks.None);
        }

        var last = Moving(1);
        _tracks.ForgetOld(2, HandTracks.None);
        _tracks.Match(TestHands.Frame(last with { Y = last.Y + furtherDown }), 2, HandTracks.None, HandTracks.None);
        Assert.Equal(comesUp ? 2 : 0, _tracks[_tracks.OfHand(0)].UpSince);
    }

    /// <summary>Two hands side by side get lost one after the other. The one that is found between them was seen last.</summary>
    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 0)]
    public void OfTwoLostHandsTheLastOneCounts(bool firstComesAgain, double upSince)
    {
        var hand = At(1, 1);
        var first = hand with { X = hand.X - 0.1 };
        Hold(first, 0, 1);
        _tracks.ForgetOld(2, HandTracks.None);
        Hold(hand with { X = hand.X + 0.1 }, 2, 2.5);
        if (firstComesAgain)
        {
            Hold(first, 2.6, 3);
        }

        _tracks.ForgetOld(4, HandTracks.None);
        _tracks.Match(TestHands.Frame(hand), 4, HandTracks.None, HandTracks.None);
        Assert.Equal(upSince, _tracks[_tracks.OfHand(0)].UpSince);
    }

    /// <summary>
    /// Of a gap only a tenth of a second counts for the 0.15 s that an arm must look lowered: one odd packet after a stall
    /// is not a lowered arm.
    /// </summary>
    [Theory]
    [InlineData(0.04, false)]
    [InlineData(0.06, true)]
    public void AfterAGapAnArmMustStillLookLowered(double longer, bool isLowered)
    {
        Hold(At(1, 1), 0, 1);
        var lowered = At(1, 1) with { Roll = 175 };
        _tracks.Match(TestHands.Frame(lowered), 1.4, HandTracks.None, HandTracks.None);
        Assert.False(_tracks[0].IsLowered);
        _tracks.Match(TestHands.Frame(lowered), 1.4 + longer, HandTracks.None, HandTracks.None);
        Assert.Equal(isLowered, _tracks[0].IsLowered);
    }

    /// <summary>The first hand gets its track back. A second one that appears there later is another hand.</summary>
    [Fact]
    public void ALostHandIsFoundAgainOnlyOnce()
    {
        Hold(At(1, 1), 0, 1);
        _tracks.ForgetOld(2, HandTracks.None);
        Hold(At(1, 1), 2, 2.1);
        var moved = At(1, 1);
        for (var packet = 1; packet <= 30; packet++)
        {
            moved = At(1, 1) with { X = At(1, 1).X + 0.01 * packet };
            _tracks.Match(TestHands.Frame(moved), 2.1 + packet / 30.0, HandTracks.None, HandTracks.None);
        }

        _tracks.Match(TestHands.Frame(moved, At(1, 1)), 3.2, HandTracks.None, HandTracks.None);
        Assert.Equal(0, _tracks[_tracks.OfHand(0)].UpSince);
        Assert.Equal(3.2, _tracks[_tracks.OfHand(1)].UpSince);
    }

    private void Hold(TestHand hand, double from, double to)
    {
        for (var packet = 0; packet <= Math.Round((to - from) * 30); packet++)
        {
            _tracks.Match(TestHands.Frame(hand), from + packet / 30.0, HandTracks.None, HandTracks.None);
        }
    }
}
