using System;
using System.Linq;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class HandPipelineTests
{
    private const double Fine = 500;

    private static readonly TestHand Fist = new("Closed_Fist");
    private static readonly TestHand Palm = new("Open_Palm");
    private static readonly TestHand Victory = new("Victory");
    private static readonly TestHand Pointing = new("Pointing_Up");

    /// <summary>At 15 packets per second a change can be seen one packet (0.07 s) late, plus one frame.</summary>
    private const double OnePacket = 0.085;

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void AimAndFist(int every)
    {
        var run = HandRun.PlayFile("aim_fist", every);
        // The zone is 0.28 wide around the middle, so 0.42 and 0.58 are 21 % and 79 % of the screen.
        Assert.Equal(0.214, run.Moments[0].AimX, 2);
        Assert.All(run.Between(0.8, 3.5), m => Assert.InRange(m.AimX, 0.77, 0.80));
        Assert.All(run.Between(0, 3.5), m => Assert.InRange(m.AimY, 0.49, 0.51));
        Assert.Equal(1, run.ShootPresses);
        Assert.InRange(run.FirstTime(m => m.ShootHeld), 1.05, 1.05 + OnePacket);
        Assert.InRange(run.FirstTime(m => !m.ShootHeld, 1.2), 2.5 + 0.08, 2.5 + 0.12 + OnePacket);
        Assert.All(run.Between(0, 3.5), m => Assert.False(m.ShieldHeld));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void GuardSurvivesAFlicker(int every)
    {
        var run = HandRun.PlayFile("palm", every);
        Assert.InRange(run.FirstTime(m => m.ShieldHeld), 0.86, 0.86 + OnePacket);
        Assert.InRange(run.FirstTime(m => !m.ShieldHeld, 1), 2.4 + 0.11, 2.4 + 0.15 + OnePacket);
        Assert.Equal(0, run.ShootPresses);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void VictoryFiresOncePerShowing(int every)
    {
        var run = HandRun.PlayFile("victory", every);
        var times = run.Moments.Where(m => m.SpecialPressed).Select(m => m.Time).ToArray();
        // Not for the short one at 0.6 s, and not again after the hand was lost and came back with the same sign.
        Assert.Equal(2, times.Length);
        Assert.InRange(times[0], 1.65 - 0.02, 1.65 + OnePacket);
        Assert.InRange(times[1], 4.75 - 0.02, 4.75 + OnePacket);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void LostHandStopsFiringAndComesBackWhereItIs(int every)
    {
        var run = HandRun.PlayFile("hand_lost", every);
        Assert.True(run.Between(0.9, 1.0).All(m => m.ShootHeld));
        Assert.All(run.Between(1.3, 3.45), m => Assert.True(m is { ShootHeld: false, ShieldHeld: true, IsTracked: false }));
        // It stays where it was, then starts at the hand instead of flying there.
        Assert.All(run.Between(1.3, 3.45), m => Assert.Equal(0.679, m.AimX, 2));
        var back = run.FirstTime(m => m.IsTracked, 2);
        Assert.InRange(back, 3.48, 3.5 + OnePacket);
        Assert.Equal(0.321, run.Between(back, 5).First().AimX, 2);
    }

    [Theory]
    [InlineData("two_hands", 0.214, 0.3, 3.0, 1)]
    [InlineData("two_hands", 0.214, 0.3, 3.0, 2)]
    [InlineData("crossing", 0.5, 0.0, 2.5, 1)]
    [InlineData("crossing", 0.5, 0.0, 2.5, 2)]
    [InlineData("passing", 0.5, 0.0, 2.5, 1)]
    [InlineData("passing", 0.5, 0.0, 2.5, 2)]
    public void OtherHandsNeverMoveTheAimOrTheTrigger(string file, double aim, double fistFrom, double fistUntil, int every)
    {
        var run = HandRun.PlayFile(file, every);
        Assert.All(run.Moments, m => Assert.InRange(m.AimX, aim - 0.01, aim + 0.01));
        Assert.Equal(1, run.ShootPresses);
        Assert.True(run.Between(fistFrom + 0.2, fistUntil).All(m => m is { ShootHeld: true, ShieldHeld: false }));
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void RubbishBetweenPacketsChangesNothing(int every)
    {
        var run = HandRun.PlayFile("rubbish", every);
        Assert.Equal(1, run.ShootPresses);
        Assert.InRange(run.FirstTime(m => m.ShootHeld), 0.55, 0.55 + OnePacket);
        Assert.True(run.Between(0.7, 1.5).All(m => m.ShootHeld));
        Assert.All(run.Moments, m => Assert.InRange(m.AimX, 0.31, 0.33));
    }

    [Fact]
    public void SpecialNeedsAQuarterSecondFromTheFirstVictoryPacket()
    {
        var run = new HandRun(Fine).Show(1, Fine, Pointing).Show(1, Fine, Victory);
        Assert.InRange(run.FirstTime(m => m.SpecialPressed), 1.25 - 1e-6, 1.255);
        Assert.Equal(1, run.Specials);
        Assert.Equal(0, new HandRun(Fine).Show(1, Fine, Pointing).Show(0.24, Fine, Victory).Show(1, Fine, Pointing).Specials);
    }

    [Theory]
    [InlineData("Closed_Fist", 0.14, 1)]
    [InlineData("Closed_Fist", 0.16, 2)]
    [InlineData("Pointing_Up", 0.26, 1)] // A shape the game does not use counts only when the off-time of the sign is over.
    [InlineData("Pointing_Up", 0.28, 2)]
    public void SpecialNeedsAnotherShapeForAMomentBeforeItFiresAgain(string shape, double seconds, int expected) =>
        Assert.Equal(expected, new HandRun(Fine).Show(1, Fine, Victory).Show(seconds, Fine, new TestHand(shape)).Show(1, Fine, Victory).Specials);

    [Theory]
    [InlineData("Victory", 1)]
    [InlineData("Pointing_Up", 1)] // Seen for a single packet, so it was no real other shape.
    public void LosingTheHandDoesNotArmTheSpecialAgain(string firstShapeAfterwards, int expected)
    {
        var run = new HandRun().Show(1, 30, Victory).Wait(1).Show(1 / 30.0, 30, new TestHand(firstShapeAfterwards)).Show(1, 30, Victory);
        Assert.Equal(expected, run.Specials);
    }

    [Fact]
    public void HandIsLostAfterAQuarterSecondWithoutIt()
    {
        var run = new HandRun(Fine).Show(1, 50, Fist).Show(1, 50);
        // The last packet with the hand was shown at 0.98 s.
        Assert.InRange(run.FirstTime(m => !m.IsTracked, 0.1), 0.98 + 0.25, 0.98 + 0.255);
        Assert.False(run.Moments[^1].ShootHeld);
    }

    [Fact]
    public void ShortGapKeepsTheFistAndDoesNotPressAgain()
    {
        var run = new HandRun().Show(1, 30, Fist).Show(0.2, 30).Show(1, 30, Fist);
        Assert.Equal(1, run.ShootPresses);
        Assert.True(run.Between(0.2, 2.1).All(m => m.ShootHeld));
    }

    [Fact]
    public void PressesSurviveSeveralPacketsInOneSlowFrame()
    {
        // One rendered frame of 0.5 s gets 15 packets at once: closing the fist and opening it again.
        var run = new HandRun(2).Show(2, 30, t => [t < 1 ? Pointing : t < 1.2 ? Fist : Palm]);
        Assert.Equal(1, run.ShootPresses);
        Assert.False(run.Moments[^1].ShootHeld);
    }

    [Fact]
    public void AimUsesTheTunedFilterAndFollower()
    {
        var expected = new AimSmoother(1.0, 2.0);
        var pipeline = new HandPipeline();
        for (var packet = 0; packet < 40; packet++)
        {
            var x = 0.48 + 0.1 * Math.Sin(packet * 0.4);
            pipeline.AddPacket(TestHands.FrameAt(packet / 25.0, Palm with { X = x }));
            var (filtered, _) = expected.Update((x - 0.5) / 0.28 + 0.5, 0.5, packet / 25.0);
            pipeline.Step(10);
            Assert.Equal(filtered, pipeline.AimX, 5);
        }
    }

    [Fact]
    public void MirroredCameraIsTurnedAroundOnce()
    {
        var pipeline = new HandPipeline { MirrorX = true };
        pipeline.AddPacket(TestHands.Frame(Palm with { X = 0.58 }));
        Assert.Equal(0.42f, pipeline.Reading.X, 4);
        Assert.Equal(0.214, pipeline.AimX, 2);
    }

    [Fact]
    public void ReadingTellsShapeSizeAndTilt()
    {
        var pipeline = new HandPipeline();
        pipeline.AddPacket(TestHands.Frame(new TestHand("Open_Palm", 0.4, 0.6, 0.1) { Roll = 30 }));
        var reading = pipeline.Reading;
        Assert.True(reading.IsTracked);
        Assert.Equal(GestureKind.OpenPalm, reading.Shape);
        Assert.Equal(0.1f, reading.Size, 3);
        Assert.Equal(30f, reading.TiltDegrees, 0.1f);
        Assert.Equal((0.4f, 0.6f), (reading.X, reading.Y));
    }

    [Fact]
    public void CalibrationMovesTheZoneToTheHandAndResetForgetsIt()
    {
        var run = new HandRun().Show(0.5, 30, Palm with { X = 0.7, Y = 0.6 });
        run.Pipeline.ApplyCalibration(ActiveZone.FromHand(0.7, 0.58, 0.08), 0.08f);
        run.Show(0.5, 30, Palm with { X = 0.7, Y = 0.6 });
        Assert.Equal(0.5, run.Moments[^1].AimX, 2);
        Assert.Equal(0.5, run.Moments[^1].AimY, 2);
        // A spectator's small hand is ignored now, and accepted again after the reset.
        run.Wait(1).Show(1, 30, new TestHand("Closed_Fist", 0.7, 0.5, 0.04));
        Assert.False(run.Moments[^1].IsTracked);
        run.Pipeline.ResetCalibration();
        run.Show(0.2, 30, new TestHand("Closed_Fist", 0.7, 0.5, 0.04));
        Assert.True(run.Moments[^1].IsTracked);
        Assert.Equal(0.17, run.Pipeline.Zone.Width, 6);
    }

    private static HandRun Calibrated()
    {
        var run = new HandRun().Show(0.5, 30, Palm);
        run.Pipeline.ApplyCalibration(ActiveZone.FromHand(0.5, 0.48, 0.08), 0.08f);
        return run.Show(0.5, 30, Palm);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(0.2)]
    public void ChangingHandsBringsTheAimBackWithinASecond(double bothVisible)
    {
        // The other hand is 60 cm away: 0.38 of the picture at this distance.
        var other = new TestHand("Closed_Fist", 0.12, 0.45);
        var run = Calibrated().Show(bothVisible + 1e-9, 30, Palm, other).Show(1, 30, other);
        Assert.True(run.Moments[^1].IsTracked);
        Assert.InRange(run.Moments[^1].AimX, 0.2, 0.8);
        Assert.True(run.Moments[^1].ShootHeld);
    }

    [Fact]
    public void HandComingUpFromBelowFindsItsZoneWhereItWas()
    {
        var run = Calibrated().Wait(1);
        var zone = run.Pipeline.Zone;
        run.Show(1, 30, t => [Palm with { Y = Math.Max(0.5, 0.95 - t * 1.2) }]);
        Assert.Equal(zone, run.Pipeline.Zone);
        Assert.Equal(0.5, run.Moments[^1].AimY, 2);
    }

    [Theory]
    [InlineData(495, false)]
    [InlineData(505, true)]
    public void ZoneWaitsHalfASecondForANewHand(int milliseconds, bool hasMoved)
    {
        var run = Calibrated().Wait(1);
        var zone = run.Pipeline.Zone;
        for (var ms = 0; ms <= milliseconds; ms++)
        {
            run.Pipeline.AddPacket(TestHands.FrameAt(2 + ms / 1000.0, Palm with { X = 0.8 }));
        }

        Assert.Equal(hasMoved, zone != run.Pipeline.Zone);
    }

    [Fact]
    public void WithoutAHandTheZoneFitsAPlayerAtTheFloorMark()
    {
        var zone = new HandPipeline().Zone;
        Assert.Equal((0.5, 0.5), (Math.Round(zone.CenterX, 6), Math.Round(zone.CenterY, 6)));
        Assert.Equal((0.28, 0.24), (Math.Round(zone.Width, 6), Math.Round(zone.Height, 6)));
    }

    /// <summary>1 is a hand held up, 0 an arm that hangs down in the picture.</summary>
    private static TestHand Arm(string shape, double x, double up) => new(shape, x, 0.88 - 0.38 * up) { Roll = 175 * (1 - up) };

    /// <summary>
    /// The forearm swings down sideways around the elbow, which is that many picture heights below the knuckles. Until it
    /// counts as lowered it drags the zone along.
    /// </summary>
    [Theory]
    [InlineData(0.29, 110)]
    [InlineData(0.24, 175)]
    [InlineData(0.20, 175)]
    public void AnArmThatSinksLeavesTheZoneWhereThePlayerPlays(double forearm, double lowestTilt)
    {
        TestHand Swung(double share)
        {
            var (sin, cos) = Math.SinCos(share * lowestTilt * Math.PI / 180);
            return Palm with { X = 0.5 + forearm * sin / HandGeometry.PictureAspect, Y = 0.5 + forearm * (1 - cos), Roll = share * lowestTilt };
        }

        var run = Calibrated();
        var zone = run.Pipeline.Zone;
        var wasDragged = false;
        for (var packet = 0; packet < 15; packet++)
        {
            wasDragged |= run.Show(1 / 30.0, 30, Swung(packet / 15.0)).Pipeline.Zone != zone;
        }

        Assert.True(wasDragged);
        run.Show(1, 30, Swung(1));
        Assert.Equal(zone, run.Pipeline.Zone);
        run.Show(0.5, 30, t => [Swung(1 - t / 0.5)]).Show(1, 30, Palm);
        Assert.Equal(zone, run.Pipeline.Zone);
        Assert.Equal(0.5, run.Moments[^1].AimY, 2);
    }

    /// <summary>Resting guards, as if the hand was gone. It never attacks, confirms a menu or wastes the special.</summary>
    [Theory]
    [InlineData("Closed_Fist")]
    [InlineData("Victory")]
    [InlineData("Pointing_Up")]
    public void AHangingArmOnlyGuards(string shape)
    {
        var run = Calibrated().Show(0.4, 30, t => [Arm("Open_Palm", 0.5, 1 - t / 0.4)]).Show(2, 30, Arm(shape, 0.5, 0));
        Assert.Equal(0, run.ShootPresses);
        Assert.Equal(0, run.Specials);
        Assert.All(run.Between(1.8, 3.4), m => Assert.True(m is { ShootHeld: false, ShieldHeld: true, IsTracked: true }));
        Assert.True(run.Pipeline.Reading.IsLowered);
        Assert.False(run.Pipeline.Reading.IsRaisedPalm);
    }

    [Fact]
    public void AfterARestThePlayerFightsOnWhileAParentPoints()
    {
        var parent = new TestHand("Pointing_Up", 0.7, 0.42, 0.09);
        var run = Calibrated().Show(0.3, 30, Fist, parent)
            .Show(0.4, 30, t => [Arm("Closed_Fist", 0.5, 1 - t / 0.4), parent]).Show(1, 30, Arm("Closed_Fist", 0.5, 0), parent)
            .Show(0.4, 30, t => [Arm("Closed_Fist", 0.5, t / 0.4), parent]).Show(0.3, 30, Fist, parent);
        Assert.Equal(0.5f, run.Pipeline.Reading.X, 2);
        Assert.True(run.Moments[^1].ShootHeld);
        // The zone had moved to the parent's hand, and is back as soon as the player's has settled.
        run.Show(0.5, 30, Fist, parent);
        Assert.Equal(0.5, run.Moments[^1].AimX, 2);
    }

    [Fact]
    public void OnePacketWithAnotherHandInsteadOfThePlayersDoesNotStopTheAttack()
    {
        var run = Calibrated().Show(1, 30, Fist).Show(1 / 30.0, 30, Pointing with { X = 0.36, Y = 0.8 }).Show(1, 30, Fist);
        Assert.Equal(1, run.ShootPresses);
        Assert.True(run.Between(1.2, 3).All(m => m.ShootHeld));
    }

    /// <summary>It was in the picture all the time, so what counts is when it came up.</summary>
    [Theory]
    [InlineData(0.4)]
    [InlineData(0.8)]
    public void TheZoneWaitsForAHandThatHungInThePicture(double riseSeconds)
    {
        var run = Calibrated().Show(0.5, 30, Palm, Arm("Closed_Fist", 0.3, 0));
        run.Show(riseSeconds, 30, t => [Arm("Open_Palm", 0.5, Math.Max(0, 1 - t / 0.4)), Arm("Closed_Fist", 0.3, t / riseSeconds)]);
        run.Show(1, 30, Arm("Open_Palm", 0.5, 0), Arm("Closed_Fist", 0.3, 1));
        Assert.Equal(0.3f, run.Pipeline.Reading.X, 2);
        Assert.InRange(run.Moments[^1].AimX, 0.4, 0.6);
        Assert.InRange(run.Moments[^1].AimY, 0.3, 0.7);
    }

    /// <summary>The tracker loses the closing hand for a moment, and the player's other hand rests at the hip.</summary>
    [Theory]
    [InlineData(0.4, 0.08)]
    [InlineData(0.6, 0.08)]
    [InlineData(2.0, 0.08)]
    [InlineData(0.6, 0.065)]
    [InlineData(0.6, 0.055)]
    public void TheOtherHandAtTheHipDoesNotKeepTheAim(double lostFor, double restingSize)
    {
        var resting = new TestHand("Closed_Fist", 0.36, 0.8, restingSize) { Roll = 95 };
        var run = Calibrated().Show(1, 30, Palm, resting).Show(lostFor, 30, resting).Show(0.5, 30, Fist, resting);
        Assert.Equal(0.5f, run.Pipeline.Reading.X, 2);
        Assert.True(run.Moments[^1].ShootHeld);
    }

    [Fact]
    public void ChangingHandsWorksWhileTheOldOneHangsInThePicture()
    {
        var run = Calibrated().Show(0.4, 30, t => [Palm with { X = 0.62, Y = 0.5 + t, Roll = Math.Min(175, 500 * t) }]);
        run.Show(1, 30, Palm with { X = 0.62, Y = 0.88, Roll = 175 }, new TestHand("Closed_Fist", 0.3, 0.45));
        Assert.Equal(0.3f, run.Pipeline.Reading.X, 2);
        Assert.InRange(run.Moments[^1].AimX, 0.2, 0.8);
        Assert.True(run.Moments[^1].ShootHeld);
    }

    /// <summary>The last player still stands there with a hanging arm when the next one steps up.</summary>
    [Fact]
    public void TheNextPlayersPalmIsSeenAfterAReset()
    {
        var run = Calibrated();
        run.Pipeline.ResetCalibration();
        run.Pipeline.LooksForPalm = true;
        run.Show(1, 30, Palm with { Y = 0.88, Roll = 175 }, new TestHand("Open_Palm", 0.75, 0.45, 0.07));
        Assert.Equal(0.75f, run.Pipeline.Reading.X, 2);
        Assert.True(run.Pipeline.Reading.IsRaisedPalm);
    }

    [Theory]
    [InlineData(39, 0.5, 0.08, "Open_Palm", true)]
    [InlineData(41, 0.5, 0.08, "Open_Palm", false)]
    [InlineData(10, 0.74, 0.08, "Open_Palm", true)]
    [InlineData(10, 0.76, 0.08, "Open_Palm", false)]
    [InlineData(10, 0.5, 0.051, "Open_Palm", true)]
    [InlineData(10, 0.5, 0.049, "Open_Palm", false)]
    [InlineData(10, 0.5, 0.08, "Closed_Fist", false)]
    public void OnlyAnOpenHandHeldUpIsARaisedPalm(double tilt, double y, double size, string shape, bool isRaised) =>
        Assert.Equal(isRaised, HandReading.Of(TestHands.Sample(new TestHand(shape, 0.5, y, size) { Roll = tilt })).IsRaisedPalm);

    [Fact]
    public void ZoneIsDraggedAlongLikeAMouseMat()
    {
        var run = new HandRun().Show(0.6, 30, Palm).Show(1, 30, t => [Palm with { X = 0.5 + 0.3 * t }]);
        Assert.InRange(run.Pipeline.Zone.CenterX, 0.59, 0.61);
        // Coming back moves the crosshair at once instead of crossing a dead stretch first.
        run.Show(0.5, 30, t => [Palm with { X = 0.79 - 0.2 * t }]);
        Assert.InRange(run.Moments[^1].AimX, 0.80, 0.88);
    }
}
