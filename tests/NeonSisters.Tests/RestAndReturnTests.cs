using System;
using System.Linq;
using NeonSisters.Core;
using NeonSisters.Gestures;
using Xunit;
using static NeonSisters.Tests.BoothScene;

namespace NeonSisters.Tests;

/// <summary>
/// A player rests, changes hands or is hidden for a moment, while other people are in the picture. Whatever happens in
/// between: the player's hand gets the aim back, and the aim still fits.
/// </summary>
public class RestAndReturnTests
{
    private const double Packet = 1 / 30.0;

    /// <summary>In the player's other hand, held in front of the belly.</summary>
    private static readonly TestHand Glass = Fist with { X = 0.32, Y = 0.72, Roll = -70 };
    private static readonly TestHand FriendsGlass = Fist with { X = 0.78, Y = 0.62, Roll = 30 };

    /// <summary>
    /// A parent raises the palm that starts the visit and lets the arm hang, then the child plays. The tutorial
    /// calibrates again, with the child's hand.
    /// </summary>
    [Theory]
    [InlineData(0.065)]
    [InlineData(0.08)]
    public void TheSecondCalibrationMakesTheChildThePlayer(double childSize)
    {
        var parent = Palm with { X = 0.68, Y = 0.45 };
        var child = Fist with { X = 0.42, Y = 0.62, Size = childSize };
        var scene = new BoothScene().Calibrate(parent)
            .Show(0.4, share => [Arm(parent, 1 - share)]).Show(0.5, Arm(parent, 0))
            .Show(0.4, share => [Arm(parent, 0), Swung(child, 1 - share, true, 0.2)]).Show(1.5, Arm(parent, 0), child);
        Assert.True(scene.HasAim(child));
        scene.Apply(child);
        scene.Show(1, Arm(parent, 0), child).Show(0.4, share => [Arm(parent, share), child]).Show(2, parent, child);
        Assert.True(scene.HasAim(child));
        Assert.True(scene.Hand.ShootHeld);
    }

    /// <summary>
    /// The palm starts the visit, and the visitor lowers the arm for a moment to look at the tutorial. A glass fills in,
    /// is held still and would be calibrated.
    /// </summary>
    [Theory]
    [InlineData(false, 0.95)]
    [InlineData(false, 1.5)]
    [InlineData(true, 0.95)]
    [InlineData(true, 1.5)]
    public void TheSecondCalibrationDoesNotMakeAGlassThePlayer(bool isFriends, double edge)
    {
        var palm = Palm with { Y = 0.45 };
        var glass = isFriends ? FriendsGlass : Glass;
        var scene = new BoothScene(edge: edge) { Hand = { LooksForPalm = true } };
        scene.Show(0.5, glass).Show(0.4, share => [Swung(palm, 1 - share, true), glass]).Show(0.8, palm, glass);
        scene.Apply(palm);
        scene.Hand.LooksForPalm = false;
        scene.Show(0.3, palm, glass).Show(0.4, share => [Swung(palm, share, true), glass]).Show(1, Swung(palm, 1, true), glass);
        Assert.True(scene.HasAim(glass));
        var zone = scene.Hand.Zone;
        scene.Apply(glass);
        Assert.Equal(zone, scene.Hand.Zone);
        scene.Show(0.4, share => [Swung(palm, 1 - share, true), glass]);
        Assert.InRange(scene.SecondsUntilAim(palm, 4, palm, glass), 0, 0.35);
        Assert.False(scene.Hand.ShootHeld);
    }

    /// <summary>Nobody was steady for long enough, and at the end of the 5 s there is no hand. The last seen one is taken.</summary>
    [Fact]
    public void TheSecondCalibrationNeedsNoHandInThePicture()
    {
        var scene = new BoothScene().Calibrate(Palm).Show(1, Palm).Show(1);
        scene.Apply(Palm with { X = 0.4 });
        Assert.Equal(0.4, scene.Hand.Zone.CenterX, 2);
        Assert.InRange(scene.SecondsUntilAim(Palm, 4, Palm), 0, 0.35);
    }

    /// <summary>The glass was there all the time, but the tracker misses it for a moment while the player's arm rests.</summary>
    [Theory]
    [InlineData(0.3, 30)]
    [InlineData(0.5, 30)]
    [InlineData(0.8, 30)]
    [InlineData(0.5, 15)]
    public void AGlassThatWasMissedForAMomentHasNotComeUp(double missed, double rate)
    {
        var palm = Palm with { Y = 0.45 };
        var scene = new BoothScene(rate, 0.95).Calibrate(palm).Show(2, palm, Glass).Show(0.4, share => [Swung(palm, share, true), Glass])
            .Show(0.6, Glass).Show(missed).Show(0.4, Glass).Show(0.4, share => [Swung(palm, 1 - share, true), Glass]);
        Assert.InRange(scene.SecondsUntilAim(palm, 4, palm, Glass), 0, 0.35);
    }

    /// <summary>The other hand is at the hip with its fingers about level, and turns a little during the rest.</summary>
    [Fact]
    public void AHandAtTheHipThatTurnsALittleHasNotComeUp()
    {
        var palm = Palm with { Y = 0.45 };
        TestHand Hip(double share) => Fist with { X = 0.33, Y = 0.74, Roll = -104 + 10 * share };
        var scene = new BoothScene(edge: 0.95).Calibrate(palm).Show(2, palm, Hip(0)).Show(0.4, share => [Swung(palm, share, true), Hip(0)])
            .Show(0.3, Hip(0)).Show(0.4, share => [Hip(share)]).Show(0.6, Hip(1)).Show(0.4, share => [Swung(palm, 1 - share, true), Hip(1)]);
        Assert.InRange(scene.SecondsUntilAim(palm, 4, palm, Hip(1)), 0, 0.35);
    }

    [Theory]
    [InlineData(true, 0.29, 0.40, 0.4)]
    [InlineData(true, 0.29, 0.45, 0.6)]
    [InlineData(true, 0.24, 0.50, 0.3)]
    [InlineData(false, 0.29, 0.40, 0.4)]
    [InlineData(false, 0.29, 0.50, 0.6)]
    [InlineData(false, 0.24, 0.50, 0.4)]
    public void AfterARestBelowThePictureThePlayerGetsTheAimBack(bool towardTheCamera, double forearm, double y, double swing)
    {
        // The neighbour stands so far away that the zone has to move there, and then does not reach the player.
        var player = Fist with { Y = y };
        var neighbour = Palm with { X = 0.8, Y = 0.45 };
        var scene = new BoothScene(edge: 0.95).Calibrate(player).Show(0.5, player, neighbour)
            .Show(swing, share => [Swung(player, share, towardTheCamera, forearm), neighbour])
            .Show(1.5, Swung(player, 1, towardTheCamera, forearm), neighbour)
            .Show(swing, share => [Swung(player, 1 - share, towardTheCamera, forearm), neighbour]);
        Assert.InRange(scene.SecondsUntilAim(player, 1, player, neighbour), 0, 0.35);
    }

    /// <summary>One visitor alone, with a drink or a phone in the other hand.</summary>
    [Theory]
    [InlineData(true, 0.45, 80, 0.72)]
    [InlineData(true, 0.50, 80, 0.72)]
    [InlineData(false, 0.45, 80, 0.72)]
    [InlineData(false, 0.50, 30, 0.66)]
    public void TheHandWithTheDrinkGivesTheAimBack(bool towardTheCamera, double y, double tilt, double drinkY)
    {
        var player = Palm with { Y = y };
        var drink = Fist with { X = 0.32, Y = drinkY, Roll = -tilt };
        var scene = new BoothScene(edge: 0.95).Calibrate(player).Show(2, player, drink)
            .Show(0.4, share => [Swung(player, share, towardTheCamera), drink]).Show(1.5, Swung(player, 1, towardTheCamera), drink)
            .Show(0.4, share => [Swung(player, 1 - share, towardTheCamera), drink]);
        Assert.InRange(scene.SecondsUntilAim(player, 1, player, drink), 0, 0.35);
    }

    /// <summary>The tracker misses some packets of a fast move across the screen, and a parent points at it.</summary>
    [Theory]
    [InlineData(0.06, 0.09, 30, 4)]
    [InlineData(0.06, 0.09, 15, 3)]
    [InlineData(0.08, 0.09, 30, 6)]
    public void AFastMoveAcrossTheScreenKeepsTheAim(double size, double parentSize, double rate, int missed)
    {
        var player = Fist with { Y = 0.6, Size = size };
        var parent = new TestHand("Pointing_Up", size < 0.07 ? 0.73 : 0.8, 0.5, parentSize);
        var reach = ActiveZone.FromHand(0.5, 0.6, size).Width * 0.54;
        var (from, to) = (player with { X = 0.5 - reach }, player with { X = 0.5 + reach });
        var scene = new BoothScene(rate).Calibrate(player).Show(1, player, parent)
            .Show(0.4, share => [player with { X = 0.5 - reach * share }, parent]).Show(0.5, from, parent).Show(missed / rate, parent);
        Assert.InRange(scene.SecondsUntilAim(to, 1, to, parent), 0, 0.08);
    }

    /// <summary>The arm goes on until it hangs below the picture, so it is lost before it counts as lowered.</summary>
    [Theory]
    [InlineData(false, 0.29, 0.95, 0.4)]
    [InlineData(false, 0.29, 0.95, 1.0)]
    [InlineData(true, 0.29, 0.95, 0.4)]
    [InlineData(true, 0.29, 0.95, 1.0)]
    [InlineData(true, 0.29, 0.80, 0.4)]
    [InlineData(false, 0.24, 0.80, 0.4)]
    public void AnArmThatSinksOutOfThePictureLeavesTheZoneWhereItWas(bool towardTheCamera, double forearm, double lastSeenY, double rise)
    {
        var scene = new BoothScene(edge: lastSeenY).Calibrate(Palm).Show(1, Palm);
        var (zone, x, y) = (scene.Hand.Zone, scene.Hand.AimX, scene.Hand.AimY);
        scene.Show(0.4, share => [Swung(Palm, share, towardTheCamera, forearm)]).Show(1.5, Swung(Palm, 1, towardTheCamera, forearm));
        Assert.Equal(zone, scene.Hand.Zone);
        scene.Show(rise, share => [Swung(Palm, 1 - share, towardTheCamera, forearm)]).Show(3, Palm);
        Assert.Equal(x, scene.Hand.AimX, 1);
        Assert.Equal(y, scene.Hand.AimY, 1);
    }

    /// <summary>The arm drops and comes up again so quickly that the hand is still the same one for the tracker.</summary>
    [Theory]
    [InlineData(0.0, 30, true)]
    [InlineData(0.2, 30, true)]
    [InlineData(0.2, 15, true)]
    [InlineData(0.2, 30, false)]
    public void AShortDropOfTheArmLeavesTheZoneWhereItWas(double restsFor, double rate, bool towardTheCamera)
    {
        var scene = new BoothScene(rate, 0.95).Calibrate(Palm).Show(1, Palm);
        var y = scene.Hand.AimY;
        scene.Show(0.4, share => [Swung(Palm, share, towardTheCamera)]).Show(restsFor)
            .Show(0.4, share => [Swung(Palm, 1 - share, towardTheCamera)]).Show(2, Palm);
        Assert.InRange(scene.Hand.AimY, y - 0.1, y + 0.1);
    }

    /// <summary>The player aims a little beyond the edge of the screen and holds still. Then the tracker misses the fist for a while.</summary>
    [Theory]
    [InlineData(0.4, 30)]
    [InlineData(0.6, 30)]
    [InlineData(1.0, 30)]
    [InlineData(0.6, 15)]
    public void AHandThatWasMissedAtTheEdgeOfTheScreenKeepsItsAim(double missed, double rate)
    {
        var far = Fist with { X = 0.73 };
        var scene = new BoothScene(rate, 0.95).Calibrate(Fist).Show(1, Fist).Show(0.35, share => [Fist with { X = 0.5 + 0.24 * share }])
            .Show(0.1, share => [Fist with { X = 0.74 - 0.01 * share }]).Show(0.2, far);
        var zone = scene.Hand.Zone.CenterX;
        Assert.InRange(scene.Hand.AimX, 0.97, 1);
        scene.Show(missed).Show(1, far);
        Assert.Equal(zone, scene.Hand.Zone.CenterX, 2);
        Assert.InRange(scene.Hand.AimX, 0.95, 1);
    }

    private static readonly TestHand OldHand = Palm with { X = 0.6, Y = 0.45 };
    private static readonly TestHand NewHand = Fist with { X = 0.36, Y = 0.45 };

    /// <summary>The usual way: the new hand comes up, and then the old one goes down.</summary>
    private static BoothScene ChangeHands() => new BoothScene(edge: 0.95).Calibrate(OldHand).Show(1, OldHand)
        .Show(0.4, share => [OldHand, Swung(NewHand, 1 - share, true)]).Show(0.2, OldHand, NewHand)
        .Show(0.4, share => [Swung(OldHand, share, true), NewHand]).Show(1.5, NewHand);

    [Theory]
    [InlineData(0.80)]
    [InlineData(0.72)]
    public void AfterChangingHandsAPointingParentDoesNotGetTheAim(double parentX)
    {
        var parent = new TestHand("Pointing_Up", parentX, 0.42, 0.09);
        var scene = ChangeHands();
        Assert.True(scene.HasAim(NewHand));
        scene.Show(0.4, share => [NewHand, Swung(parent, 1 - share, true)]).Show(1.5, NewHand, parent);
        Assert.True(scene.HasAim(NewHand));
        Assert.True(scene.Hand.ShootHeld);
    }

    [Fact]
    public void AfterChangingHandsAShortLossKeepsTheZone()
    {
        var scene = ChangeHands();
        var aimed = NewHand with { X = NewHand.X + 0.08 };
        scene.Show(0.3, share => [NewHand with { X = NewHand.X + 0.08 * share }]).Show(0.3, aimed);
        var aim = scene.Hand.AimX;
        scene.Show(0.6).Show(1.2, aimed);
        Assert.InRange(scene.Hand.AimX, aim - 0.1, aim + 0.1);
    }

    /// <summary>The old arm hangs in the picture. After some seconds the new one rests as well, for two seconds.</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(3.8)]
    [InlineData(6.0)]
    public void AShortRestAfterChangingHandsDoesNotPauseTheGame(double playedFor)
    {
        var scene = new BoothScene().Calibrate(OldHand).Show(0.4, share => [Arm(OldHand, 1 - share), Arm(NewHand, share)])
            .Show(playedFor, Arm(OldHand, 0), NewHand).Show(0.4, share => [Arm(OldHand, 0), Arm(NewHand, 1 - share)]);
        Assert.Equal(0, AbsentAfter(scene, 2, Arm(OldHand, 0), Arm(NewHand, 0)));
    }

    [Theory]
    [InlineData(0.50, 0.42)]
    [InlineData(0.53, 0.42)]
    [InlineData(0.50, 0.38)]
    public void TheZoneIsBackAfterAParentPointedDuringTheRest(double comesUpAt, double parentY)
    {
        var parent = new TestHand("Pointing_Up", 0.7, parentY, 0.09);
        var up = Fist with { X = comesUpAt };
        var scene = new BoothScene().Calibrate(Fist).Show(0.3, Fist, parent);
        var (x, y) = (scene.Hand.AimX, scene.Hand.AimY);
        scene.Show(0.4, share => [Arm(Fist, 1 - share), parent]).Show(1, Arm(Fist, 0), parent);
        Assert.True(scene.HasAim(parent));
        scene.Show(0.4, share => [Arm(up, share), parent]).Show(1, up, parent)
            .Show(0.3, share => [Fist with { X = comesUpAt + (0.5 - comesUpAt) * share }, parent]).Show(1, Fist, parent);
        Assert.True(scene.HasAim(Fist));
        Assert.Equal(x, scene.Hand.AimX, 1);
        Assert.Equal(y, scene.Hand.AimY, 1);
    }

    /// <summary>The first arm hangs in the picture. Later it comes up to support the elbow of the one that plays.</summary>
    [Theory]
    [InlineData(4, true)]
    [InlineData(5, false)]
    [InlineData(30, false)]
    public void AfterFiveSecondsTheHandThatPlaysIsThePlayers(double playedFor, bool oldOneGetsTheAim)
    {
        var right = Palm with { X = 0.6 };
        var left = Fist with { X = 0.36 };
        var scene = new BoothScene().Calibrate(right)
            .Show(0.4, share => [Arm(right, 1 - share), Arm(left, share)]).Show(playedFor, Arm(right, 0), left);
        Assert.True(scene.HasAim(left));
        Assert.True(scene.Hand.ShootHeld);
        scene.Show(0.4, share => [Arm(right, 0.55 * share), left]).Show(1, Arm(right, 0.55), left);
        Assert.Equal(oldOneGetsTheAim, scene.HasAim(right));
        Assert.Equal(!oldOneGetsTheAim, scene.Hand.ShootHeld);
    }

    /// <summary>The hand that has played for long rests for a second, while somebody who came later holds a hand up.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePlayersOtherHandGetsTheAimBackToo(bool oldArmHangsInThePicture)
    {
        var right = Palm with { X = 0.6 };
        var left = Fist with { X = 0.36 };
        var neighbour = Palm with { X = 0.75, Y = 0.45 };
        TestHand[] old = oldArmHangsInThePicture ? [Arm(right, 0)] : [];
        var scene = new BoothScene().Calibrate(right).Show(0.4, share => [Arm(right, 1 - share)]).Show(1, old)
            .Show(0.4, share => [Arm(left, share), .. old]).Show(6, [left, .. old]).Show(1, [left, neighbour, .. old]);
        Assert.True(scene.HasAim(left));
        scene.Show(0.4, share => [Arm(left, 1 - share), neighbour, .. old]).Show(1, [Arm(left, 0), neighbour, .. old]);
        Assert.True(scene.HasAim(neighbour));
        scene.Show(0.4, share => [Arm(left, share), neighbour, .. old]);
        Assert.InRange(scene.SecondsUntilAim(left, 1, [left, neighbour, .. old]), 0, 0.35);
    }

    /// <summary>A stretched arm before the rest and a bent one afterwards: the hand is further away and looks smaller.</summary>
    [Theory]
    [InlineData(0.066, false)]
    [InlineData(0.060, false)]
    [InlineData(0.062, true)]
    public void AHandThatComesBackSmallerIsThePlayersAgain(double sizeAfterwards, bool hasGlass)
    {
        TestHand[] glass = hasGlass ? [Glass] : [];
        var player = Fist with { Size = sizeAfterwards };
        var parent = new TestHand("Pointing_Up", 0.75, 0.42);
        var scene = new BoothScene(edge: 0.95).Calibrate(Fist).Show(1, [Fist, .. glass]).Show(0.4, share => [Swung(Fist, share, true), .. glass])
            .Show(1, glass).Show(0.4, share => [Swung(player, 1 - share, true), .. glass]).Show(6, [player, .. glass]);
        scene.Show(0.4, share => [player, Arm(parent, share)]).Show(2, player, parent);
        Assert.True(scene.HasAim(player));
        Assert.True(scene.Hand.ShootHeld);
    }

    /// <summary>Somebody walks past in front of the camera, and the neighbour's hand is seen again first.</summary>
    [Theory]
    [InlineData(0.40, 0.2)]
    [InlineData(0.60, 0.2)]
    [InlineData(0.80, 0.1)]
    public void ANeighbourWhoIsSeenAgainFirstDoesNotBecomeThePlayer(double hiddenFor, double neighbourIsSeenEarlier)
    {
        var neighbour = Palm with { X = 0.8, Y = 0.45 };
        var scene = new BoothScene().Calibrate(Fist).Show(3, Fist, neighbour)
            .Show(neighbourIsSeenEarlier, Fist).Show(hiddenFor - neighbourIsSeenEarlier).Show(neighbourIsSeenEarlier, neighbour);
        Assert.InRange(scene.SecondsUntilAim(Fist, 1, Fist, neighbour), 0, 0.35);
    }

    [Theory]
    [InlineData(0.4)]
    [InlineData(0.7)]
    public void AfterAStallOfTheTrackerThePlayerHasTheAimAtOnce(double seconds)
    {
        var player = Fist with { Size = 0.075 };
        var parent = new TestHand("Pointing_Up", 0.78, 0.42, 0.09);
        var scene = new BoothScene().Calibrate(player).Show(3, player, parent);
        scene.Run.Wait(seconds);
        Assert.True(scene.Show(Packet, player, parent).HasAim(player));
    }

    /// <summary>
    /// The player walks away. A bystander points at the screen once and lets the arm hang, so near to the player's place
    /// that it could be the player's other hand, or further away.
    /// </summary>
    [Theory]
    [InlineData(0.7, false)]
    [InlineData(0.7, true)]
    [InlineData(0.8, true)]
    public void ABystandersHangingArmDoesNotKeepTheVisitAlive(double x, bool pointsOnce)
    {
        var bystander = Palm with { X = x, Y = 0.45 };
        var scene = new BoothScene().Calibrate(Fist).Show(2, Fist, Arm(bystander, 0))
            .Show(0.3, share => [Fist with { X = 0.5 - 0.4 * share }, Arm(bystander, 0)]).Show(2, Arm(bystander, 0));
        if (pointsOnce)
        {
            scene.Show(0.4, share => [Arm(bystander, share)]).Show(1, bystander);
            Assert.True(scene.HasAim(bystander));
            scene.Show(0.4, share => [Arm(bystander, 1 - share)]);
        }

        Assert.True(AbsentAfter(scene, 10.5, Arm(bystander, 0)) > 5);
        // Whoever raises a hand now is there at once.
        Assert.InRange(scene.SecondsUntilAim(Fist, 1, Arm(bystander, 0), Fist), 0, 0.04);
    }

    /// <summary>The player talks to a friend and lets the arm hang in the picture: a rest first, then the visit ends.</summary>
    [Fact]
    public void AnArmThatHangsForLongCountsAsGone()
    {
        var scene = new BoothScene().Calibrate(Fist).Show(1, Fist).Show(0.4, share => [Arm(Fist, 1 - share)]);
        var zone = scene.Hand.Zone;
        Assert.Equal(0, AbsentAfter(scene, 4.5, Arm(Fist, 0)));
        Assert.True(scene.Hand.Reading.IsLowered);
        Assert.InRange(AbsentAfter(scene, 5.6, Arm(Fist, 0)), 5, 5.5);
        // It comes back slowly. The zone waits for it as after every rest.
        scene.Show(0.6, share => [Arm(Fist, share)]).Show(1, Fist);
        Assert.True(scene.HasAim(Fist));
        Assert.True(scene.Hand.ShootHeld);
        Assert.Equal(zone, scene.Hand.Zone);
    }

    /// <summary>Shows the hands for a while and returns how long the player counts as gone at the end of it.</summary>
    private static double AbsentAfter(BoothScene scene, double seconds, params TestHand[] hands)
    {
        var arbiter = new InputArbiter(HandPipeline.HandLostSeconds);
        arbiter.Update(true, false, 0, Packet);
        for (var packet = 0; packet < seconds / Packet; packet++)
        {
            scene.Show(Packet, hands);
            arbiter.Update(scene.Hand.Reading.IsTracked, false, 0, Packet);
        }

        return arbiter.AbsentSeconds;
    }

    /// <summary>The arm swings up within 0.4 s, and its fingers point up after 0.17 s of that.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ThePlayersHandIsBackAfterAThirdOfASecondAlsoWhenTheStandInLeaves(bool standInLeaves)
    {
        var standIn = Palm with { X = 0.3 };
        TestHand[] after = standInLeaves ? [Fist] : [Fist, standIn];
        var scene = new BoothScene().Calibrate(Fist).Show(0.4, share => [Arm(Fist, 1 - share)]).Show(0.3, Arm(Fist, 0)).Show(1, Arm(Fist, 0), standIn);
        scene.Show(0.4, share => [Arm(Fist, share), standIn]);
        Assert.True(scene.HasAim(standIn));
        Assert.InRange(scene.SecondsUntilAim(Fist, 1, after), 0.05, 0.12);
    }

    [Fact]
    public void OneOddPacketAfterAGapDoesNotStopTheAttack()
    {
        var scene = new BoothScene(edge: 0.95).Calibrate(Fist).Show(1, Fist).Show(0.2).Show(Packet, Fist with { Roll = 120 }).Show(1, Fist);
        Assert.Equal(1, scene.Run.ShootPresses);
        Assert.All(scene.Run.Moments.Where(moment => moment.Time > 1), moment => Assert.True(moment.ShootHeld));
    }

    /// <summary>A slow tracker that misses every second packet of a hanging arm still finds out that it hangs.</summary>
    [Fact]
    public void AnArmCountsAsLoweredAlsoWhenManyPacketsAreMissing()
    {
        var scene = new BoothScene(15).Calibrate(Fist);
        for (var packet = 0; packet < 3; packet++)
        {
            scene.Show(1 / 15.0).Show(1 / 15.0, Fist with { Roll = 120 });
        }

        Assert.True(scene.Hand.Reading.IsLowered);
    }
}
