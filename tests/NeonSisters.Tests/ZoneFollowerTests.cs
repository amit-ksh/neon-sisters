using System;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class ZoneFollowerTests
{
    private static readonly ActiveZone Start = new(0.5, 0.5, 0.2, 0.16);
    private readonly ZoneFollower _follower = new(Start);

    private static HandReading Hand(double x, bool isLowered = false, double y = 0.5) => new(true, (float)x, (float)y, 0.08f, IsLowered: isLowered);

    /// <summary>The player's hand stays there: packets every 1/30 s from one time to another, both included.</summary>
    private void Hold(double x, double from, double to, double y = 0.5)
    {
        for (var packet = 0; packet <= Math.Round((to - from) * 30); packet++)
        {
            _follower.Update(Hand(x, y: y), true, from + packet / 30.0);
        }
    }

    [Theory]
    [InlineData(0.47, true)]
    [InlineData(0.53, false)]
    public void OnlyADragJustBeforeTheArmSankIsUndone(double loweredAfter, bool isUndone)
    {
        _follower.Update(Hand(0.7), true, 0);
        var dragged = _follower.Zone;
        Assert.NotEqual(Start, dragged);
        Hold(0.7, 1 / 30.0, loweredAfter - 1 / 30.0);
        _follower.Update(Hand(0.7, isLowered: true), true, loweredAfter);
        Assert.Equal(isUndone ? Start : dragged, _follower.Zone);
    }

    [Fact]
    public void AllOfASlowDragIsUndone()
    {
        for (var packet = 0; packet < 30; packet++)
        {
            _follower.Update(Hand(0.64 + packet * 0.005), true, packet / 30.0);
        }

        _follower.Update(Hand(0.8, isLowered: true), true, 1);
        Assert.Equal(Start, _follower.Zone);
        // Undone once: what the hand drags after the rest counts from there.
        _follower.Update(Hand(0.8, isLowered: true), true, 1.03);
        Assert.Equal(Start, _follower.Zone);
    }

    [Theory]
    [InlineData(0.47, false)]
    [InlineData(0.53, true)]
    public void TwoDragsWithAPauseAreTwoDrags(double pause, bool areTwo)
    {
        _follower.Update(Hand(0.7), true, 0);
        var first = _follower.Zone;
        Hold(0.7, 1 / 30.0, pause - 1 / 30.0);
        _follower.Update(Hand(0.75), true, pause);
        _follower.Update(Hand(0.75, isLowered: true), true, pause + 0.03);
        Assert.Equal(areTwo ? first : Start, _follower.Zone);
    }

    /// <summary>Within 0.15 s the tracker has only missed a packet or two, and the zone goes on following.</summary>
    [Theory]
    [InlineData(0.14, false)]
    [InlineData(0.16, true)]
    public void AHandThatWasMissingGetsTimeToSettle(double missing, bool settles)
    {
        Hold(0.5, 0, 0.5);
        _follower.Update(Hand(0.7), true, 0.5 + missing);
        Assert.Equal(settles, _follower.Zone == Start);
        Hold(0.7, 0.53 + missing, 0.95 + missing);
        Assert.Equal(settles, _follower.Zone == Start);
        Hold(0.7, 0.98 + missing, 1.05 + missing);
        Assert.NotEqual(Start, _follower.Zone);
    }

    /// <summary>The arm sinks out of the picture and is up again so soon that nobody noticed the loss.</summary>
    [Fact]
    public void AfterAShortGapADragIsUndoneWhenTheHandIsSomewhereElse()
    {
        Hold(0.5, 0, 0.5);
        Hold(0.7, 0.53, 0.6);
        Hold(0.55, 0.8, 1.5);
        Assert.Equal(Start, _follower.Zone);
    }

    /// <summary>
    /// The hand drags the zone along and is lost. If it is still there afterwards, the zone is too. Somewhere else the
    /// zone starts from where it was before that drag.
    /// </summary>
    [Theory]
    [InlineData(0.70, 0.57)]
    [InlineData(0.728, 0.598)] // A little further out than before: the zone goes along.
    [InlineData(0.672, 0.57)]
    [InlineData(0.732, 0.732)] // More than 15 % of the zone away from where it was lost.
    [InlineData(0.62, 0.50)] // Reached by the zone from before the drag.
    [InlineData(0.20, 0.20)]
    public void ALostHandThatIsStillThereKeepsTheZoneItDragged(double seenAgainAt, double expectedCentre)
    {
        Hold(0.5, 0, 0.5);
        Hold(0.7, 0.53, 0.6);
        Assert.Equal(0.57, _follower.Zone.CenterX, 5);
        _follower.Release();
        Assert.Equal(Start, _follower.Zone);
        Hold(seenAgainAt, 1.2, 1.8);
        Assert.Equal(expectedCentre, _follower.Zone.CenterX, 5);
    }

    /// <summary>The zone is lower than it is wide, so up and down 15 % of it are less.</summary>
    [Theory]
    [InlineData(0.300, 0.404)]
    [InlineData(0.278, 0.382)]
    [InlineData(0.322, 0.404)]
    [InlineData(0.274, 0.294)]
    [InlineData(0.326, 0.346)]
    public void TheSameCountsUpAndDown(double seenAgainAt, double expectedCentre)
    {
        Hold(0.5, 0, 0.5);
        Hold(0.5, 0.53, 0.6, 0.3);
        _follower.Release();
        Hold(0.5, 1.2, 1.8, seenAgainAt);
        Assert.Equal(expectedCentre, _follower.Zone.CenterY, 5);
    }

    /// <summary>A glass in the other hand has the aim for a second and drags the zone as well.</summary>
    [Fact]
    public void AlsoAfterSomebodyElseHadTheAim()
    {
        Hold(0.7, 0, 0.2);
        _follower.Release();
        _follower.Start(0.7);
        for (var packet = 0; packet < 30; packet++)
        {
            _follower.Update(Hand(0.2 + 0.02 * Math.Max(0, packet - 16)), false, 0.7 + packet / 30.0);
        }

        Assert.InRange(_follower.Zone.CenterX, 0.25, 0.45);
        _follower.Start(1.7);
        Assert.Equal(Start, _follower.Zone);
        Hold(0.7, 1.7, 2.3);
        Assert.Equal(0.57, _follower.Zone.CenterX, 5);
    }

    [Fact]
    public void ADragThatWasTakenBackCountsOnlyForTheNextReturn()
    {
        Hold(0.5, 0, 0.5);
        Hold(0.7, 0.53, 0.6);
        _follower.Release();
        Hold(0.55, 1.2, 1.8);
        Assert.Equal(Start, _follower.Zone);
        _follower.Release();
        Hold(0.7, 2.4, 3);
        Assert.Equal(0.7, _follower.Zone.CenterX, 5);
        // The same after the zone was put somewhere else.
        _follower.Place(Start);
        Hold(0.7, 3.03, 3.1);
        _follower.Release();
        _follower.Place(Start);
        Hold(0.7, 4, 4.6);
        Assert.Equal(0.7, _follower.Zone.CenterX, 5);
    }

    [Fact]
    public void PlacingTheZoneForgetsWhatWasBefore()
    {
        _follower.Update(Hand(0.7), true, 0);
        var placed = Start with { CenterX = 0.7 };
        _follower.Place(placed);
        _follower.Update(Hand(0.7, isLowered: true), true, 0.1);
        Assert.Equal(placed, _follower.Zone);
        // The same when somebody else had the aim last.
        _follower.Update(Hand(0.7), false, 0.15);
        _follower.Place(placed);
        _follower.Start(0.15);
        Assert.Equal(placed, _follower.Zone);
        // Placing also ends the wait for a hand that came up: from now on the zone follows at once.
        _follower.Place(Start);
        _follower.Update(Hand(0.7), true, 0.2);
        Assert.NotEqual(Start, _follower.Zone);
    }

    [Fact]
    public void AHandThatLeavesThePictureTakesItsDragBack()
    {
        _follower.Update(Hand(0.7), true, 0);
        _follower.Release();
        Assert.Equal(Start, _follower.Zone);
        Assert.Equal(Start, _follower.PlayersZone);
    }

    [Fact]
    public void ADragIsUndoneOnlyOnce()
    {
        _follower.Update(Hand(0.7), true, 0);
        // A hand that has been up for long takes over, and the zone moves to it at once.
        _follower.Start(-1);
        _follower.Update(Hand(0.2), false, 0.1);
        var moved = _follower.Zone;
        Assert.NotEqual(Start, moved);
        _follower.Release();
        Assert.Equal(moved, _follower.Zone);
    }

    [Fact]
    public void ThePlayersZoneIsKeptWhileSomebodyElseHasTheAim()
    {
        Hold(0.7, 0, 0.97);
        var own = _follower.Zone;
        _follower.Update(Hand(0.75), true, 1);
        // Another hand takes over: what the player's dragged on its way out does not count.
        _follower.Start(1);
        Assert.Equal(own, _follower.PlayersZone);
        _follower.Update(Hand(0.2), false, 1.6);
        Assert.NotEqual(own, _follower.Zone);
        Assert.Equal(own, _follower.PlayersZone);
        // Somebody else is replaced by somebody else.
        _follower.Start(2);
        _follower.Update(Hand(0.9), false, 2.6);
        Assert.NotEqual(own, _follower.Zone);
        Assert.Equal(own, _follower.PlayersZone);
        _follower.Start(3);
        Assert.Equal(own, _follower.Zone);
        // It waits for the hand to settle, which came up at 3 s.
        _follower.Update(Hand(0.2), true, 3.45);
        Assert.Equal(own, _follower.Zone);
        _follower.Update(Hand(0.2), true, 3.55);
        Assert.NotEqual(own, _follower.Zone);
        Assert.Equal(_follower.Zone, _follower.PlayersZone);
    }

    [Fact]
    public void WhoeverBecomesThePlayerBringsTheZoneAlong()
    {
        _follower.Start(-1);
        _follower.Update(Hand(0.2), false, 0);
        Assert.Equal(Start, _follower.PlayersZone);
        _follower.Update(Hand(0.2), true, 0.1);
        Assert.NotEqual(Start, _follower.PlayersZone);
        Assert.Equal(_follower.Zone, _follower.PlayersZone);
    }
}
