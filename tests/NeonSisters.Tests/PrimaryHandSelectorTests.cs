using System;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class PrimaryHandSelectorTests
{
    private const double Rate = 30;
    private static readonly ActiveZone Zone = ActiveZone.InTheMiddle(0.08);

    private readonly PrimaryHandSelector _selector = new();
    private double _now;

    private static TestHand Hand(double x, double size = 0.08, double y = 0.5) => new("Open_Palm", x, y, size);

    /// <summary>Shows one packet and returns the x of the chosen hand, or null.</summary>
    private double? Show(params TestHand[] hands)
    {
        _now += 1 / Rate;
        var index = _selector.Select(TestHands.Frame(hands), Zone, _now);
        return index == PrimaryHandSelector.NoHand ? null : hands[index].X;
    }

    private double? ShowFor(double seconds, params TestHand[] hands)
    {
        double? chosen = null;
        for (var packet = 0; packet < Math.Round(seconds * Rate); packet++)
        {
            chosen = Show(hands);
        }

        return chosen;
    }

    /// <summary>Asks for the hands of every packet; the argument goes from 0 to 1.</summary>
    private void ShowMoving(double seconds, Func<double, TestHand[]> hands)
    {
        var packets = Math.Round(seconds * Rate);
        for (var packet = 1; packet <= packets; packet++)
        {
            Show(hands(packet / packets));
        }
    }

    private void StartCalibrated(double x = 0.5)
    {
        ShowFor(0.5, Hand(x));
        _selector.Calibrate(0.08f);
    }

    /// <summary>1 is a hand held up, 0 an arm that hangs down in the picture.</summary>
    private static TestHand Arm(double x, double up, double size = 0.08) => Hand(x, size, 0.88 - 0.38 * up) with { Roll = 175 * (1 - up) };

    [Fact]
    public void TheLargestHandIsThePlayerWhenNobodyWasThere() =>
        Assert.Equal(0.7, Show(Hand(0.2, 0.05), Hand(0.7), Hand(0.4, 0.06)));

    [Fact]
    public void EmptyPacketHasNoHand() => Assert.Null(Show());

    [Fact]
    public void ChangingOrderNeverChangesThePlayer()
    {
        StartCalibrated(0.45);
        for (var packet = 0; packet < 60; packet++)
        {
            Assert.Equal(0.45, packet % 2 == 0 ? Show(Hand(0.45), Hand(0.6, 0.1)) : Show(Hand(0.6, 0.1), Hand(0.45)));
            Assert.False(_selector.FollowedChanged);
        }
    }

    [Theory]
    [InlineData(15)]
    [InlineData(30)]
    public void HandSweepingPastTheOtherKeepsItsName(double rate)
    {
        StartCalibrated(0.3);
        // The player sweeps right while the other hand sweeps left, at the same height. They cross at 0.5.
        for (var time = 0.0; time < 1; time += 1 / rate)
        {
            _now += 1 / rate - 1 / Rate;
            var player = 0.3 + 0.4 * time;
            Assert.Equal(player, Show(Hand(0.7 - 0.4 * time), Hand(player)));
        }
    }

    [Fact]
    public void LoneHandOnAnotherTrackIsNotThePlayer()
    {
        StartCalibrated();
        ShowFor(0.2, Hand(0.5), Hand(0.6));
        Assert.Null(Show(Hand(0.6)));
        Assert.Equal(0.5, Show(Hand(0.6), Hand(0.5)));
    }

    [Theory]
    [InlineData(0.7)] // It went on.
    [InlineData(0.4)] // It stopped.
    public void FastHandIsFoundAgainAfterMissingPackets(double foundAt)
    {
        // 2 picture heights a second, then nothing for 0.2 s. Looking ahead 0.1 s is 0.2 heights wrong either way.
        StartCalibrated(0.1);
        for (var x = 0.15; x < 0.42; x += 0.05)
        {
            Show(Hand(x), Hand(0.9));
        }

        for (var missing = 0; missing < 5; missing++)
        {
            Assert.Null(Show(Hand(0.9)));
        }

        Assert.Equal(foundAt, Show(Hand(0.9), Hand(foundAt)));
        Assert.False(_selector.FollowedChanged);
    }

    [Theory]
    [InlineData(0.24, false)]
    [InlineData(0.26, true)]
    public void AJumpOfAQuarterPictureHeightIsAnotherHand(double heights, bool isOther)
    {
        StartCalibrated();
        Assert.Equal(isOther, Show(Hand(0.5 + heights / HandGeometry.PictureAspect)) == null);
    }

    [Theory]
    [InlineData(0.0648, 0.095, false)] // The tracker may have missed the player's hand for a moment.
    [InlineData(0.0648, 0.105, true)]
    [InlineData(0.0632, 0.105, false)]
    public void ANewHandTakesOverAfterATenthOfASecondWhenItIsAboutAsBig(double size, double seconds, bool takesOver)
    {
        StartCalibrated();
        _selector.Select(TestHands.Frame(Hand(0.8, size)), Zone, _now + 0.01);
        var index = _selector.Select(TestHands.Frame(Hand(0.8, size)), Zone, _now + seconds);
        Assert.Equal(takesOver, index != PrimaryHandSelector.NoHand);
    }

    [Fact]
    public void AHandThatAppearsWhileThePlayersIsMissedGetsNothing()
    {
        StartCalibrated();
        Assert.Null(Show(Hand(0.7)));
        for (var packet = 0; packet < 60; packet++)
        {
            Assert.Equal(0.5, Show(Hand(0.7), Hand(0.5)));
        }
    }

    [Theory]
    [InlineData(0.45, false)]
    [InlineData(0.55, true)]
    public void HandThatWasThereBeforeTakesOverAfterHalfASecond(double seconds, bool takesOver)
    {
        StartCalibrated();
        ShowFor(1, Hand(0.5), Hand(0.75));
        Assert.Equal(takesOver, ShowFor(seconds, Hand(0.75)).HasValue);
    }

    [Theory]
    [InlineData(0.0485, true)]
    [InlineData(0.0475, false)]
    public void HandsOfPeopleFurtherBackAreIgnored(double size, bool counts)
    {
        StartCalibrated();
        ShowFor(0.6);
        Assert.Equal(counts, Show(Hand(0.5, size)).HasValue);
    }

    [Fact]
    public void WithoutCalibrationEveryHandCounts()
    {
        ShowFor(0.3, Hand(0.5));
        ShowFor(0.6);
        Assert.Equal(0.9, Show(Hand(0.9, 0.03)));
    }

    [Theory]
    [InlineData(0.41, 1.0, true)] // 1.5 zone widths are 0.42 of the picture.
    [InlineData(0.43, 1.0, false)]
    [InlineData(0.43, 1.45, false)]
    [InlineData(0.43, 1.55, true)]
    public void AtFirstOnlyHandsNearTheZoneCount(double offset, double goneFor, bool counts)
    {
        StartCalibrated();
        ShowFor(goneFor - 1 / Rate);
        Assert.Equal(counts, Show(Hand(0.5 + offset)).HasValue);
    }

    [Theory]
    [InlineData(1.42, 0.25, false)]
    [InlineData(1.42, 0.35, true)]
    [InlineData(1.38, 1.00, false)]
    public void BeforeCalibrationAClearlyBiggerHandTakesOver(double factor, double seconds, bool takesOver)
    {
        Assert.Equal(0.55, ShowFor(0.3, Hand(0.55, 0.055)));
        // The first packet with both hands starts the clock.
        Show(Hand(0.55, 0.055), Hand(0.45, 0.055 * factor));
        Assert.Equal(takesOver ? 0.45 : 0.55, ShowFor(seconds, Hand(0.55, 0.055), Hand(0.45, 0.055 * factor)));
    }

    [Theory]
    [InlineData(0.055, 0.066, 0.25, false)]
    [InlineData(0.055, 0.066, 0.35, true)]
    [InlineData(0.062, 0.066, 0.35, true)]
    [InlineData(0.055, 0.062, 1.00, false)] // Less than 80 % of the player's hand, so it is not the player either.
    [InlineData(0.066, 0.080, 1.00, false)] // Came alone and is as big as the player's: the player's other hand.
    public void ASmallStandInGivesWayToAHandOfThePlayersSize(double standIn, double size, double seconds, bool givesWay)
    {
        StartCalibrated();
        ShowFor(0.6);
        Assert.Equal(0.55, ShowFor(0.3, Hand(0.55, standIn)));
        Show(Hand(0.55, standIn), Hand(0.45, size));
        Assert.Equal(givesWay ? 0.45 : 0.55, ShowFor(seconds, Hand(0.55, standIn), Hand(0.45, size)));
    }

    [Fact]
    public void ASmallStandInGivesWayWhereverThePlayerComesBack()
    {
        StartCalibrated(0.65);
        ShowFor(1.6);
        Assert.Equal(0.1, ShowFor(1, Hand(0.1, 0.055)));
        Assert.Equal(0.9, ShowFor(0.4, Hand(0.1, 0.055), Hand(0.9)));
    }

    [Theory]
    [InlineData(0.6, 0.27, 0.35, true)]
    [InlineData(0.6, 0.27, 0.25, false)]
    [InlineData(0.6, 0.29, 1.00, false)] // One zone width is 0.28 of the picture: too far from where it was lost.
    [InlineData(4.6, 0.10, 0.35, true)]
    [InlineData(4.8, 0.10, 1.00, false)] // The 5 s are over before the 0.3 s: the hand that played meanwhile is the player's now.
    public void AHandThatWasThereBeforeOnlyFillsIn(double lostFor, double offset, double seconds, bool playerIsBack)
    {
        StartCalibrated();
        ShowFor(1, Hand(0.5), Hand(0.75));
        Assert.Equal(0.75, ShowFor(lostFor, Hand(0.75)));
        Show(Hand(0.75), Hand(0.5 - offset));
        Assert.Equal(playerIsBack ? 0.5 - offset : 0.75, ShowFor(seconds, Hand(0.75), Hand(0.5 - offset)));
    }

    /// <summary>
    /// People raise the new hand before they lower the old one. A hand that was up for longer is somebody else's, or
    /// holds a glass, and gives the aim back.
    /// </summary>
    [Theory]
    [InlineData(24, true)]
    [InlineData(26, false)]
    public void AHandThatCameUpJustBeforeIsThePlayersOther(int packetsWithBoth, bool isPlayers)
    {
        StartCalibrated();
        ShowFor(packetsWithBoth / Rate, Hand(0.5), Hand(0.3));
        Assert.Equal(0.3, ShowFor(0.6, Hand(0.3)));
        Assert.Equal(isPlayers, _selector.FollowsPlayer);
        Assert.Equal(isPlayers ? 0.3 : 0.6, ShowFor(0.4, Hand(0.3), Hand(0.6)));
    }

    /// <summary>It fills in from the start, so it is the smaller one that would take the aim from the player's.</summary>
    [Theory]
    [InlineData(5)] // Within half a second it could be mistaken for the player's hand.
    [InlineData(20)]
    public void AHandThatIsTooSmallGivesWayHoweverSoonItCame(int packetsLater)
    {
        StartCalibrated();
        ShowFor(packetsLater / Rate);
        Assert.Equal(0.6, ShowFor(1, Hand(0.6, 0.055)));
        Assert.Equal(0.5, ShowFor(0.4, Hand(0.6, 0.055), Hand(0.5)));
    }

    [Fact]
    public void MissedPacketsOfTheStandInDoNotDelayThePlayersReturn()
    {
        StartCalibrated();
        ShowFor(1, Hand(0.5), Hand(0.75));
        Assert.Equal(0.75, ShowFor(0.6, Hand(0.75)));
        for (var packet = 1; packet < 12; packet++)
        {
            _ = packet % 4 == 0 ? Show(Hand(0.5)) : Show(Hand(0.75), Hand(0.5));
        }

        Assert.Equal(0.5, Show(Hand(0.75), Hand(0.5)));
    }

    [Fact]
    public void AHandThatWasThereAllTheTimeCannotTakeTheAimFromAnother()
    {
        StartCalibrated();
        ShowFor(1, Hand(0.5), Hand(0.6), Hand(0.75, 0.085));
        Assert.Equal(0.75, ShowFor(0.6, Hand(0.6), Hand(0.75, 0.085)));
        Assert.Equal(0.75, ShowFor(2, Hand(0.6), Hand(0.75, 0.085)));
    }

    [Theory]
    [InlineData(0.08)]
    [InlineData(0.05)] // The arm is pulled back quickly, so the hand is much smaller than the one that is remembered.
    public void ThePlayerDoesNotGiveWay(double size)
    {
        StartCalibrated();
        for (var packet = 0; packet < 60; packet++)
        {
            Assert.Equal(0.5, Show(Hand(0.5, size), Hand(0.7, 0.16)));
        }
    }

    [Fact]
    public void RememberedSizeFollowsThePlayer()
    {
        // Calibrated with a stretched arm, then the hand is held closer to the shoulder and looks smaller.
        StartCalibrated();
        ShowFor(1, Hand(0.5, 0.055));
        Assert.Equal(0.055 + 0.025 * Math.Exp(-1), _selector.PlayerHandSize, 3);
        ShowFor(5, Hand(0.5, 0.055));
        Assert.Equal(0.055, _selector.PlayerHandSize, 3);
        ShowFor(0.6);
        Assert.Equal(0.5, Show(Hand(0.5, 0.04)));
    }

    /// <summary>Everything lies on one line, and the hand that sweeps past is hidden while it overlaps the player's.</summary>
    [Theory]
    [InlineData(30, 0.6)]
    [InlineData(30, 0.8)]
    [InlineData(30, 1.0)]
    [InlineData(30, 1.5)]
    [InlineData(15, 0.6)]
    [InlineData(15, 1.0)]
    [InlineData(15, 1.5)]
    public void AHandThatVanishesBehindThePlayersIsNotMixedUpWithIt(double rate, double heightsPerSecond)
    {
        foreach (var isFirst in new[] { true, false })
        {
            var selector = new PrimaryHandSelector();
            selector.Select(TestHands.Frame(Hand(0.5)), Zone, 0);
            selector.Calibrate(0.08f);
            for (var time = 1 / rate; time < 1.2 / heightsPerSecond; time += 1 / rate)
            {
                var x = 0.95 - heightsPerSecond * time / HandGeometry.PictureAspect;
                var isHidden = Math.Abs(x - 0.5) * HandGeometry.PictureAspect < 0.09;
                TestHand[] hands = isHidden ? [Hand(0.5)] : isFirst ? [Hand(x), Hand(0.5)] : [Hand(0.5), Hand(x)];
                Assert.Equal(0.5, hands[selector.Select(TestHands.Frame(hands), Zone, time)].X);
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(5)]
    [InlineData(14)]
    public void ASmallHandNearbyNeverInheritsThePlayer(int packetsLater)
    {
        StartCalibrated();
        for (var packet = 1; packet < packetsLater; packet++)
        {
            Show();
        }

        for (var packet = 0; packet < 30; packet++)
        {
            Assert.Null(Show(Hand(0.6, 0.03)));
        }

        Assert.Equal(0.5, Show(Hand(0.6, 0.03), Hand(0.5)));
        Assert.Equal(0.08, _selector.PlayerHandSize, 3);
    }

    [Theory]
    [InlineData(0.62, false)]
    [InlineData(0.58, true)]
    [InlineData(1 / 0.62, false)]
    [InlineData(1 / 0.58, true)]
    public void AHandDoesNotChangeItsSizeFromOnePacketToTheNext(double factor, bool isOther)
    {
        ShowFor(0.5, Hand(0.5));
        Assert.Equal(isOther, Show(Hand(0.52, 0.08 * factor)) == null);
    }

    [Theory]
    [InlineData(0.82, 4, false)]
    [InlineData(0.78, 1, false)]
    [InlineData(0.78, 4, true)] // After more than a tenth of a second somebody else's hand may be there instead.
    [InlineData(1 / 0.78, 1, false)]
    [InlineData(1 / 0.78, 4, true)]
    public void AfterAGapTheSizeMustFitBetter(double factor, int missing, bool isOther)
    {
        StartCalibrated();
        ShowFor(missing / Rate);
        var isFollowed = Show(Hand(0.52, 0.08 * factor)).HasValue;
        Assert.Equal(isOther, !isFollowed || _selector.FollowedChanged);
    }

    [Theory]
    [InlineData(102, 0, 0.35, true)]
    [InlineData(102, 0, 0.25, false)]
    [InlineData(98, 0, 1.0, false)]
    [InlineData(180, 45, 0.35, true)]
    [InlineData(180, 55, 1.0, false)] // The forearm points at the camera, so the tilt says nothing.
    public void AnArmThatSinksGivesWayToAHandThatIsUp(double roll, double nod, double seconds, bool givesWay)
    {
        StartCalibrated();
        var sinking = Hand(0.5, y: 0.7) with { Roll = roll, Nod = nod };
        ShowFor(0.2, sinking);
        Show(sinking, Hand(0.3));
        Assert.Equal(givesWay ? 0.3 : 0.5, ShowFor(seconds, sinking, Hand(0.3)));
    }

    [Theory]
    [InlineData(1.3, false)]
    [InlineData(1.6, true)]
    public void OnceTheArmHasHungForAWhileAHandAnywhereTakesOver(double hungFor, bool takesOver)
    {
        StartCalibrated();
        var hanging = Hand(0.5, y: 0.7) with { Roll = 170 };
        ShowFor(hungFor, hanging);
        // 0.44 of the picture away is too far during the first 1.5 s.
        Assert.Equal(takesOver ? 0.94 : 0.5, ShowFor(0.45, hanging, Hand(0.94)));
    }

    [Theory]
    [InlineData(0.050, true)]
    [InlineData(0.046, false)]
    public void WhileTheArmHangsASmallerHandMayFillIn(double size, bool fillsIn)
    {
        StartCalibrated();
        ShowMoving(0.4, share => [Arm(0.5, 1 - share)]);
        Assert.Equal(fillsIn ? 0.4 : 0.5, ShowFor(1, Arm(0.5, 0), Hand(0.4, size)));
    }

    /// <summary>Tilting a hand for a packet or two is not lowering the arm.</summary>
    [Theory]
    [InlineData(4, false)]
    [InlineData(6, true)]
    public void AnArmCountsAsLoweredAfterAMoment(int packets, bool isLowered)
    {
        StartCalibrated();
        ShowFor(packets / Rate, Hand(0.5) with { Roll = 120 });
        Assert.Equal(isLowered, _selector.IsLowered);
        Show(Hand(0.5));
        Assert.Equal(isLowered, _selector.IsLowered);
        ShowFor(5 / Rate, Hand(0.5));
        Assert.False(_selector.IsLowered);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void AfterARestThePlayersHandGetsTheAimBack(bool restsInThePicture)
    {
        var neighbour = Hand(0.75);
        StartCalibrated();
        ShowFor(1, Hand(0.5), neighbour);
        ShowMoving(0.4, share => [Arm(0.5, 1 - share), neighbour]);
        TestHand[] resting = restsInThePicture ? [Arm(0.5, 0), neighbour] : [neighbour];
        Assert.Equal(0.75, ShowFor(1, resting));
        ShowMoving(0.4, share => [Arm(0.5, share), neighbour]);
        Assert.Equal(0.5, ShowFor(0.3, Hand(0.5), neighbour));
        Assert.Equal(0.5, ShowFor(2, Hand(0.5), neighbour));
    }

    [Fact]
    public void ThePlayersOtherHandHasTheSameRights()
    {
        var neighbour = Hand(0.75);
        StartCalibrated();
        ShowFor(1);
        // The other hand plays now, rests in the picture and comes back up.
        ShowFor(1, Hand(0.4));
        ShowFor(0.5, Hand(0.4), neighbour);
        ShowMoving(0.4, share => [Arm(0.4, 1 - share), neighbour]);
        Assert.Equal(0.75, ShowFor(1, Arm(0.4, 0), neighbour));
        ShowMoving(0.4, share => [Arm(0.4, share), neighbour]);
        Assert.Equal(0.4, ShowFor(0.2, Hand(0.4), neighbour));
    }

    [Fact]
    public void ANeighbourWhoLowersTheArmDoesNotBecomeThePlayer()
    {
        StartCalibrated();
        ShowFor(1, Hand(0.5), Hand(0.75));
        Assert.Equal(0.75, ShowFor(0.6, Hand(0.75)));
        ShowMoving(0.4, share => [Arm(0.75, 1 - share)]);
        ShowFor(0.5, Arm(0.75, 0));
        Assert.Equal(0.5, ShowFor(1, Arm(0.75, 0), Hand(0.5)));
        ShowMoving(0.4, share => [Arm(0.75, share), Hand(0.5)]);
        Assert.Equal(0.5, ShowFor(1, Hand(0.75), Hand(0.5)));
    }

    [Fact]
    public void ARestingPlayerIsStillThereWhenTheOthersLeave()
    {
        StartCalibrated();
        ShowFor(0.3, Hand(0.5), Hand(0.75));
        ShowMoving(0.4, share => [Arm(0.5, 1 - share), Hand(0.75)]);
        Assert.Equal(0.75, ShowFor(1, Arm(0.5, 0), Hand(0.75)));
        Assert.Equal(0.5, ShowFor(0.6, Arm(0.5, 0)));
        Assert.True(_selector.IsLowered);
    }

    [Fact]
    public void StrangersNeverGetThePlaceOfARestingPlayer()
    {
        var neighbour = Hand(0.75);
        StartCalibrated();
        ShowFor(0.3, Hand(0.5), neighbour);
        ShowMoving(0.4, share => [Arm(0.5, 1 - share), neighbour]);
        ShowFor(1, Arm(0.5, 0), neighbour);
        // The resting arm is missed for three packets, in which so many hands flash up that every place is taken.
        Show(neighbour, Hand(0.05, y: 0.05), Hand(0.05, y: 0.5), Hand(0.05, y: 0.95));
        Show(neighbour, Hand(0.3, y: 0.05), Hand(0.3, y: 0.5), Hand(0.3, y: 0.95));
        for (var packet = 0; packet < 30; packet++)
        {
            Assert.Equal(0.75, Show(neighbour, Hand(0.95, y: 0.05), Hand(0.98, y: 0.6), Hand(0.75, y: 0.95)));
        }
    }

    [Fact]
    public void TwoHandsThatCameUpAfterThePlayersDoNotSwapTheAim()
    {
        StartCalibrated();
        ShowMoving(0.4, share => [Arm(0.5, 1 - share)]);
        Assert.Equal(0.4, ShowFor(1, Arm(0.5, 0), Hand(0.4)));
        for (var packet = 0; packet < 120; packet++)
        {
            Assert.Equal(0.4, Show(Arm(0.5, 0), Hand(0.4), Hand(0.62)));
        }
    }

    [Fact]
    public void AnArmThatHangsDownIsNeverTakenForThePlayers()
    {
        var hanging = Hand(0.4, y: 0.8) with { Roll = 170 };
        StartCalibrated();
        ShowFor(0.2, Hand(0.5), hanging);
        Assert.Null(ShowFor(4, hanging));
        Assert.Equal(0.5, Show(hanging, Hand(0.5)));
    }

    [Fact]
    public void BeforeCalibrationAHangingArmCountsOnlyWhileNobodyRaisesAHand()
    {
        var hanging = Hand(0.4, 0.12, 0.8) with { Roll = 170 };
        Assert.Equal(0.4, ShowFor(0.5, hanging));
        Assert.Equal(0.7, ShowFor(0.4, hanging, Hand(0.7, 0.07)));
        ShowFor(1);
        Assert.Equal(0.7, Show(hanging, Hand(0.7, 0.07)));
    }

    /// <summary>A visit that began with the mouse has no calibration. An arm in the picture must not keep it alive.</summary>
    [Fact]
    public void BeforeCalibrationTooAHangingArmIsNoHandAfterFiveSeconds()
    {
        var hanging = Hand(0.4, 0.12, 0.8) with { Roll = 170 };
        Assert.Equal(0.4, ShowFor(4.9, hanging));
        Assert.Null(ShowFor(0.3, hanging));
        Assert.Null(ShowFor(20, hanging));
        Assert.Equal(0.7, ShowFor(0.4, hanging, Hand(0.7, 0.07)));
    }

    [Fact]
    public void AChildWithALowHandKeepsTheAimWhileAParentPoints()
    {
        ShowFor(0.5, Hand(0.5, 0.065, 0.85));
        _selector.Calibrate(0.065f);
        Assert.Equal(0.5, ShowFor(3, Hand(0.65, 0.09, 0.4), Hand(0.5, 0.065, 0.85)));
    }

    [Theory]
    [InlineData(true, 0.7)]
    [InlineData(false, 0.4)]
    public void WhileAttractLooksForAPalmItComesFirst(bool looksForPalm, double expected)
    {
        // Somebody in front holds a cup, somebody else raises a palm.
        _selector.LooksForPalm = looksForPalm;
        var cup = new TestHand("Closed_Fist", 0.4, 0.6, 0.1);
        ShowFor(0.5, cup);
        ShowFor(0.2, cup, Hand(0.7));
        Assert.Equal(0.4, Show(cup, Hand(0.7)));
        Assert.Equal(expected, ShowFor(0.2, cup, Hand(0.7)));
        ShowFor(1);
        Assert.Equal(expected, Show(cup, Hand(0.7)));
    }

    [Fact]
    public void TwoRaisedPalmsDoNotDelayEachOther()
    {
        _selector.LooksForPalm = true;
        var cup = new TestHand("Closed_Fist", 0.3, 0.6, 0.1);
        ShowFor(0.5, cup);
        double? chosen = null;
        for (var packet = 0; packet < 12; packet++)
        {
            // Which of the two looks bigger changes with every packet.
            chosen = Show(cup, Hand(0.5, packet % 2 == 0 ? 0.08 : 0.076), Hand(0.8, 0.078));
        }

        Assert.NotEqual(0.3, chosen);
    }

    [Theory]
    [InlineData(0.07, 0.09)]
    [InlineData(0.09, 0.07)]
    public void OfTwoRaisedPalmsTheBiggerOneWins(double left, double right)
    {
        _selector.LooksForPalm = true;
        var cup = new TestHand("Closed_Fist", 0.3, 0.6, 0.1);
        ShowFor(0.5, cup);
        Assert.Equal(left > right ? 0.5 : 0.8, ShowFor(0.4, cup, Hand(0.5, left), Hand(0.8, right)));
    }

    [Fact]
    public void AfterEveryChangeAllClaimsStartAgain()
    {
        _selector.LooksForPalm = true;
        TestHand Closed(double x) => new("Closed_Fist", x);
        ShowFor(0.5, Closed(0.3), Closed(0.7));
        Assert.Equal(0.3, ShowFor(0.4, Hand(0.3), Closed(0.7)));
        Assert.Equal(0.7, ShowFor(0.4, Closed(0.3), Hand(0.7)));
        Assert.Equal(0.7, ShowFor(0.25, Hand(0.3), Closed(0.7)));
        Assert.Equal(0.3, ShowFor(0.1, Hand(0.3), Closed(0.7)));
    }

    [Fact]
    public void AClaimCountsOnlyFromTheLastChange()
    {
        StartCalibrated();
        ShowMoving(0.4, share => [Arm(0.5, 1 - share)]);
        ShowFor(0.5, Arm(0.5, 0));
        // Two hands fill in for the resting one. The bigger one comes a little later and waits as long as the first did.
        ShowFor(0.1, Arm(0.5, 0), Hand(0.36, 0.056));
        TestHand[] hands = [Arm(0.5, 0), Hand(0.36, 0.056), Hand(0.66)];
        Assert.Equal(0.36, ShowFor(0.24, hands));
        Assert.Equal(0.36, ShowFor(0.26, hands));
        Assert.Equal(0.66, ShowFor(0.1, hands));
    }

    [Fact]
    public void OfTwoHandsTheOneThatCameUpWhereThePlayerPlaysComesFirst()
    {
        StartCalibrated();
        ShowFor(0.3, Hand(0.5), Hand(0.9, 0.09));
        ShowFor(2, Hand(0.9, 0.09));
        ShowFor(1);
        Assert.Equal(0.4, Show(Hand(0.4), Hand(0.9, 0.09)));
    }

    /// <summary>A hand that was there before might be anybody's, but not one that comes up where the player's was lost.</summary>
    [Theory]
    [InlineData(0.095, false)]
    [InlineData(0.105, true)]
    public void AHandThatComesUpWhereThePlayersWasLostDoesNotWaitForOthers(double seconds, bool takesOver)
    {
        StartCalibrated();
        ShowFor(0.3, Hand(0.5), Hand(0.8));
        var frame = TestHands.Frame(Hand(0.8), Hand(0.5, y: 0.8));
        Assert.Equal(takesOver ? 1 : PrimaryHandSelector.NoHand, _selector.Select(frame, Zone, _now + seconds));
    }

    [Fact]
    public void AClaimIsNotInheritedByTheNextHand()
    {
        var small = Hand(0.55, 0.055);
        ShowFor(0.3, small);
        ShowFor(0.1, small, Hand(0.4));
        ShowFor(0.6, small);
        Assert.Equal(0.55, ShowFor(0.1, small, Hand(0.4)));
    }

    [Fact]
    public void TheBetterClaimMustLastWithoutABreak()
    {
        ShowFor(0.3, Hand(0.55, 0.055));
        for (var round = 0; round < 5; round++)
        {
            ShowFor(0.25, Hand(0.55, 0.055), Hand(0.45, 0.08));
            Assert.Equal(0.55, Show(Hand(0.55, 0.055), Hand(0.45, 0.06)));
        }
    }

    [Fact]
    public void AResetForgetsTheSizeOfTheLastPlayer()
    {
        StartCalibrated();
        ShowFor(0.6);
        Assert.Equal(0.5, ShowFor(0.3, Hand(0.5, 0.055)));
        _selector.ForgetPlayer();
        Assert.Equal(0.8, ShowFor(4 / Rate, Hand(0.8, 0.05)));
    }

    [Fact]
    public void ManyShortAppearancesNeverPushThePlayerOut()
    {
        StartCalibrated();
        for (var packet = 0; packet < 60; packet++)
        {
            var x = 0.05 + packet % 10 * 0.09;
            Assert.Equal(0.5, Show(Hand(x, y: 0.1), Hand(1 - x, y: 0.9), Hand(0.5), Hand(x, y: 0.95)));
        }
    }

    [Fact]
    public void HandsWithoutAllPointsAreSkipped()
    {
        var frame = TestHands.Frame(Hand(0.3), Hand(0.6, 0.05));
        frame.Hands[0].ValidLandmarks = 9;
        Assert.Equal(1, _selector.Select(frame, Zone, 1));
        frame.Hands[1].ValidLandmarks = 0;
        Assert.Equal(PrimaryHandSelector.NoHand, _selector.Select(frame, Zone, 1.03));
    }
}
