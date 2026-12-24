using System;
using System.Linq;
using NeonSisters.Gestures;

namespace NeonSisters.Tests;

/// <summary>People in front of the camera: a <see cref="HandRun"/> with a player, a picture that ends somewhere, and arms that swing.</summary>
/// <param name="packetsPerSecond">Speed of the tracker.</param>
/// <param name="edge">The tracker does not see hands whose middle knuckle is lower than this.</param>
internal sealed class BoothScene(double packetsPerSecond = 30, double edge = 1.5)
{
    public static readonly TestHand Palm = new("Open_Palm");
    public static readonly TestHand Fist = new("Closed_Fist");

    public HandRun Run { get; } = new();
    public HandPipeline Hand => Run.Pipeline;

    /// <summary>1 is a hand held up, 0 an arm that hangs down in the picture.</summary>
    public static TestHand Arm(TestHand up, double share) => up with { Y = 0.88 - (0.88 - up.Y) * share, Roll = 175 * (1 - share) };

    /// <summary>
    /// The forearm swings down around the elbow, toward the camera or sideways: 0 is a hand held up, 1 an arm that hangs.
    /// It is that many picture heights long.
    /// </summary>
    public static TestHand Swung(TestHand up, double share, bool towardTheCamera, double forearm = 0.29)
    {
        var degrees = share * (towardTheCamera ? 170 : 175);
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        var lower = up with { Y = up.Y + forearm * (1 - cos) };
        return towardTheCamera ? lower with { Nod = degrees } : lower with { X = up.X + forearm * sin / HandGeometry.PictureAspect, Roll = degrees };
    }

    /// <summary>Asks for the hands of every packet; the argument goes from 0 to 1.</summary>
    public BoothScene Show(double seconds, Func<double, TestHand[]> hands)
    {
        var packets = (int)Math.Round(seconds * packetsPerSecond);
        for (var packet = 1; packet <= packets; packet++)
        {
            Run.Show(1 / packetsPerSecond, packetsPerSecond, hands((double)packet / packets).Where(hand => hand.Y <= edge).ToArray());
        }

        return this;
    }

    public BoothScene Show(double seconds, params TestHand[] hands) => Show(seconds, _ => hands);

    /// <summary>The hand is held still for a moment, and then it is the player's.</summary>
    public BoothScene Calibrate(TestHand hand)
    {
        Show(0.8, hand);
        Apply(hand);
        return Show(0.3, hand);
    }

    public void Apply(TestHand hand) => Hand.ApplyCalibration(ActiveZone.FromHand(hand.X, hand.Y, hand.Size), (float)hand.Size);

    public bool HasAim(TestHand hand) =>
        Hand.SelectedHand != PrimaryHandSelector.NoHand && Math.Abs(Hand.Reading.X - hand.X) < 0.02;

    /// <summary>Seconds until that hand has the aim. Infinite if it does not get it in time.</summary>
    public double SecondsUntilAim(TestHand hand, double limit, params TestHand[] hands)
    {
        for (var packet = 1; packet <= limit * packetsPerSecond; packet++)
        {
            if (Show(1 / packetsPerSecond, hands).HasAim(hand))
            {
                return packet / packetsPerSecond;
            }
        }

        return double.PositiveInfinity;
    }
}
