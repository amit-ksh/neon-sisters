using System;
using NeonSisters.Core;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

/// <summary>What confirms a screen, first alone and then with the real hand chain in front of it.</summary>
public class ScreenConfirmTests
{
    private const double Frame = 1 / 60.0;
    private static readonly TestHand Palm = new("Open_Palm");
    private static readonly TestHand Fist = new("Closed_Fist");
    private readonly ScreenConfirm _confirm = new();

    /// <summary>Returns when it was confirmed, or null.</summary>
    private double? Run(double seconds, Func<double, bool?> hand, Func<int, bool> clicks, double acceptedFrom = 0)
    {
        for (var frame = 0; frame < seconds / Frame; frame++)
        {
            var now = frame * Frame;
            if (_confirm.Step(Frame, 0, hand(now), clicks(frame), now >= acceptedFrom))
            {
                return now;
            }
        }

        return null;
    }

    private static bool? NoHand(double now) => null;

    [Theory]
    [InlineData(28, false)]
    [InlineData(31, true)]
    public void AClickCountsAfterAQuietHalfSecond(int clickedInFrame, bool counts) =>
        Assert.Equal(counts, Run(1, NoHand, frame => frame == clickedInFrame).HasValue);

    /// <summary>Somebody who still clicks as in the fight stays where they are.</summary>
    [Fact]
    public void HammeringTheButtonConfirmsNothing()
    {
        Assert.Null(Run(20, NoHand, frame => frame % 28 == 0));
        Assert.NotNull(Run(1, NoHand, frame => frame == 35));
    }

    [Fact]
    public void EveryScreenWaitsAnew()
    {
        Assert.Null(Run(0.6, NoHand, _ => false));
        _confirm.Reset();
        Assert.Null(Run(0.4, NoHand, frame => frame == 20));
    }

    [Fact]
    public void AClickOnNothingConfirmsNothing()
    {
        Run(1, NoHand, _ => false);
        Assert.False(_confirm.Step(Frame, HoldToConfirm.NoTarget, null, true));
        Assert.True(_confirm.Step(Frame, 0, null, true));
    }

    /// <summary>The results wait for 1.5 s. A hand that opens before that is ready, a fist does not fill the ring yet.</summary>
    [Fact]
    public void AnOpenHandCountsBeforeTheScreenAccepts()
    {
        var at = Run(6, now => now is < 0.2 or > 1.2, _ => false, 1.5);
        Assert.Equal(1.5 + HoldToConfirm.DefaultHoldSeconds, at!.Value, 2.5 * Frame);
    }

    [Fact]
    public void AClickBeforeTheScreenAcceptsIsLost()
    {
        Assert.Null(Run(3, NoHand, frame => frame == 70, 1.5));
        _confirm.Reset();
        Assert.NotNull(Run(3, NoHand, frame => frame == 100, 1.5));
    }

    /// <summary>
    /// The whole way from the packets: a fist that is still closed since the fight, missed by the tracker for a moment,
    /// with a mouse that was used not long ago.
    /// </summary>
    [Theory]
    [InlineData(30, false)]
    [InlineData(30, true)]
    [InlineData(15, true)]
    public void AFistThatWasMissedForAMomentIsStillOld(int packetsPerSecond, bool mouseWasUsed)
    {
        var pipeline = new HandPipeline();
        var arbiter = new InputArbiter(HandPipeline.HandLostSeconds);
        double? Play(double from, double to, Func<double, bool> isSeen, TestHand hand)
        {
            for (var frame = (int)Math.Round(from / Frame); frame < to / Frame; frame++)
            {
                var now = frame * Frame;
                if (frame % (60 / packetsPerSecond) == 0)
                {
                    pipeline.AddPacket(TestHands.FrameAt(now, isSeen(now) ? [hand] : []));
                }

                pipeline.Step(Frame);
                arbiter.Update(pipeline.Reading.IsTracked, mouseWasUsed && frame == 5, 0, Frame);
                bool? fist = arbiter.Source == InputSource.Gesture && pipeline.Reading.IsTracked ? pipeline.ShootHeld : null;
                if (_confirm.Step(Frame, 0, fist, false))
                {
                    return now;
                }

                pipeline.ClearPresses();
            }

            return null;
        }

        Play(0, 4, _ => true, Fist);
        _confirm.Reset();
        Assert.Null(Play(4, 12, now => now is < 5 or > 5.7, Fist));
        // Opened and closed again, it is a new one.
        Assert.Null(Play(12, 13, _ => true, Palm));
        Assert.NotNull(Play(13, 14.5, _ => true, Fist));
    }
}
