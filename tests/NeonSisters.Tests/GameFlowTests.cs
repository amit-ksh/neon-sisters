using System;
using NeonSisters.Core;
using Xunit;

namespace NeonSisters.Tests;

public class GameFlowTests
{
    private const double Frame = 1 / 100.0;
    private static readonly FlowInput Here = default;

    private static GameFlow At(FlowState state)
    {
        var flow = new GameFlow();
        flow.JumpTo(state);
        return flow;
    }

    /// <summary>Runs until the screen changes, at most this long. Returns the time that took.</summary>
    private static double Run(GameFlow flow, double seconds, FlowInput input)
    {
        for (var frame = 1; frame <= Math.Round(seconds / Frame); frame++)
        {
            if (flow.Step(Frame, input))
            {
                return frame * Frame;
            }
        }

        return seconds;
    }

    private static FlowInput Absent(double seconds) => new() { AbsentSeconds = seconds };

    /// <summary>The player has been gone for <paramref name="from"/> seconds and stays away until <paramref name="to"/>.</summary>
    private static void Leave(GameFlow flow, double from, double to)
    {
        for (var gone = from; gone <= to + 1e-9; gone += Frame)
        {
            flow.Step(Frame, Absent(gone));
        }
    }

    [Theory]
    [InlineData(FlowState.Attract, 600, FlowState.Attract)]
    [InlineData(FlowState.Tutorial, 15, FlowState.Select)]
    [InlineData(FlowState.Select, 20, FlowState.Intro)]
    [InlineData(FlowState.Intro, 2.5, FlowState.Play)]
    [InlineData(FlowState.Play, 600, FlowState.Play)]
    [InlineData(FlowState.Results, 6, FlowState.Leaderboard)]
    [InlineData(FlowState.Initials, 20, FlowState.Leaderboard)]
    [InlineData(FlowState.Leaderboard, 8, FlowState.Attract)]
    public void EveryScreenHasItsTimeLimit(FlowState state, double seconds, FlowState next)
    {
        var flow = At(state);
        Assert.Equal(seconds, Run(flow, 600, Here), 1.5 * Frame);
        Assert.Equal(next, flow.State);
    }

    [Theory]
    [InlineData(FlowState.Attract, FlowState.Tutorial)]
    [InlineData(FlowState.Play, FlowState.Play)]
    public void OnlyAttractStartsAVisit(FlowState state, FlowState next)
    {
        var flow = At(state);
        flow.Step(Frame, new FlowInput { StartsVisit = true });
        Assert.Equal(next, flow.State);
    }

    [Theory]
    [InlineData(FlowState.Attract, FlowState.Attract)]
    [InlineData(FlowState.Tutorial, FlowState.Select)]
    [InlineData(FlowState.Select, FlowState.Intro)]
    [InlineData(FlowState.Intro, FlowState.Intro)]
    [InlineData(FlowState.Play, FlowState.Play)]
    [InlineData(FlowState.Results, FlowState.Results)] // Too early, see below.
    [InlineData(FlowState.Initials, FlowState.Initials)]
    [InlineData(FlowState.Leaderboard, FlowState.Attract)]
    public void AConfirmedChoiceMovesOnWhereThereIsAChoice(FlowState state, FlowState next)
    {
        var flow = At(state);
        flow.Step(Frame, new FlowInput { Confirmed = true });
        Assert.Equal(next, flow.State);
    }

    [Fact]
    public void ResultsCannotBeSkippedInTheFirstSecondAndAHalf()
    {
        var flow = At(FlowState.Results);
        Assert.False(flow.AcceptsConfirm);
        Assert.Equal(1.5, Run(flow, 5, new FlowInput { Confirmed = true }), 1.5 * Frame);
    }

    [Theory]
    [InlineData(FlowState.Tutorial, FlowState.Select)]
    [InlineData(FlowState.Play, FlowState.Results)]
    [InlineData(FlowState.Initials, FlowState.Leaderboard)]
    public void AFinishedScreenMovesOn(FlowState state, FlowState next)
    {
        var flow = At(state);
        flow.Step(Frame, new FlowInput { ScreenDone = true });
        Assert.Equal(next, flow.State);
    }

    [Theory]
    [InlineData(true, FlowState.Initials)]
    [InlineData(false, FlowState.Leaderboard)]
    public void OnlyScoresForTheBoardAskForInitials(bool asks, FlowState next)
    {
        var flow = At(FlowState.Results);
        flow.AsksForInitials = asks;
        Run(flow, 10, Here);
        Assert.Equal(next, flow.State);
    }

    [Theory]
    [InlineData(FlowState.Tutorial)]
    [InlineData(FlowState.Select)]
    [InlineData(FlowState.Intro)]
    [InlineData(FlowState.Play)]
    public void AMissingPlayerPausesAfterOneSecondAndEndsTheVisitAfterFive(FlowState state)
    {
        var flow = At(state);
        Run(flow, 1, Here);
        Leave(flow, 0, 0.99);
        Assert.False(flow.IsPaused);
        Leave(flow, 1, 1);
        Assert.True(flow.IsPaused);
        Assert.False(flow.AcceptsConfirm);
        Assert.Equal(1, flow.PatienceLeft, 6);
        Leave(flow, 1.01, 4.99);
        Assert.Equal(state, flow.State);
        Assert.Equal(0.0025, flow.PatienceLeft, 6);
        Leave(flow, 5, 5);
        Assert.Equal(FlowState.Attract, flow.State);
        Assert.False(flow.IsPaused);
    }

    [Fact]
    public void AScreenOpenedWithoutAPlayerWaitsForOneFirst()
    {
        var flow = At(FlowState.Select);
        Run(flow, 0.95, Absent(999));
        Assert.False(flow.IsPaused);
        Assert.Equal(FlowState.Select, flow.State);
        Assert.Equal(5 - 0.95, Run(flow, 60, Absent(999)), 1.5 * Frame);
        Assert.Equal(FlowState.Attract, flow.State);
    }

    [Theory]
    [InlineData(FlowState.Results, 6)]
    [InlineData(FlowState.Leaderboard, 8)]
    public void ScoresStayWhenThePlayerLowersTheArm(FlowState state, double seconds)
    {
        var flow = At(state);
        Assert.Equal(seconds, Run(flow, 60, Absent(30)), 1.5 * Frame);
    }

    [Fact]
    public void InitialsAreSavedWhenThePlayerLeaves()
    {
        var flow = At(FlowState.Initials);
        Leave(flow, 0, 4.9);
        Assert.Equal(FlowState.Initials, flow.State);
        Assert.False(flow.IsPaused);
        Leave(flow, 4.91, 5.01);
        Assert.Equal(FlowState.Leaderboard, flow.State);
    }

    [Fact]
    public void AReturningPlayerGetsHalfASecondAndLosesNoTime()
    {
        var flow = At(FlowState.Select);
        Run(flow, 2, Here);
        Run(flow, 3, Absent(2));
        Run(flow, 0.45, Here);
        Assert.True(flow.IsPaused);
        Assert.Equal(1, flow.PatienceLeft);
        // Gone again for a blink: the half second starts over.
        Run(flow, 0.1, Absent(0.3));
        Run(flow, 0.45, Here);
        Assert.True(flow.IsPaused);
        Run(flow, 0.1, Here);
        Assert.False(flow.IsPaused);
        Assert.InRange(flow.StateSeconds, 2, 2.1);
    }

    [Fact]
    public void TrackerTroublePausesWithoutEndingTheVisit()
    {
        var flow = At(FlowState.Play);
        Run(flow, 15, new FlowInput { TrackerDown = true, AbsentSeconds = 0.9 });
        Assert.Equal(FlowState.Play, flow.State);
        Assert.True(flow.IsPaused);
    }

    [Theory]
    [InlineData(FlowState.Attract, FlowState.Tutorial)]
    [InlineData(FlowState.Tutorial, FlowState.Select)]
    [InlineData(FlowState.Select, FlowState.Intro)]
    [InlineData(FlowState.Intro, FlowState.Play)]
    [InlineData(FlowState.Play, FlowState.Results)]
    [InlineData(FlowState.Results, FlowState.Leaderboard)]
    [InlineData(FlowState.Initials, FlowState.Leaderboard)]
    [InlineData(FlowState.Leaderboard, FlowState.Attract)]
    public void StaffKeysWorkOnEveryScreenEvenWhilePaused(FlowState state, FlowState next)
    {
        var flow = At(state);
        Leave(flow, 0, 2);
        flow.Step(Frame, new FlowInput { StaffSkip = true, AbsentSeconds = 2 });
        Assert.Equal(next, flow.State);
        flow = At(state);
        Leave(flow, 0, 2);
        Assert.True(flow.Step(Frame, new FlowInput { StaffReset = true, AbsentSeconds = 2 }));
        Assert.Equal(FlowState.Attract, flow.State);
    }

    [Fact]
    public void ScreensThatAreNotBuiltYetAreSkipped()
    {
        var flow = new GameFlow(FlowState.Tutorial, FlowState.Initials, FlowState.Leaderboard);
        flow.Step(Frame, new FlowInput { StartsVisit = true });
        Assert.Equal(FlowState.Select, flow.State);
        flow.JumpTo(FlowState.Results);
        flow.AsksForInitials = true;
        Run(flow, 10, Here);
        Assert.Equal(FlowState.Attract, flow.State);
    }

    /// <summary>A tracker that sees the hand now and then must not hold the booth for ever.</summary>
    [Theory]
    [InlineData(0.30, 0.5)]
    [InlineData(0.45, 0.3)]
    public void AHandThatComesAndGoesDoesNotPauseForEver(double seen, double gone)
    {
        var flow = At(FlowState.Play);
        var arbiter = new InputArbiter(0.25);
        var time = 0.0;
        while (time < 30 && flow.State == FlowState.Play)
        {
            time += Frame;
            arbiter.Update(time < 2 || (time > 4 && (time - 4) % (seen + gone) < seen), false, 0, Frame);
            flow.Step(Frame, Absent(arbiter.AbsentSeconds));
        }

        Assert.Equal(FlowState.Attract, flow.State);
        Assert.InRange(time, 6.5, 9);
    }

    [Fact]
    public void APlayerWhoComesBackAtTheLastMomentPlaysOn()
    {
        var flow = At(FlowState.Play);
        Run(flow, 2, Here);
        Leave(flow, 0.25, 4.9);
        Run(flow, 0.52, Here);
        Assert.Equal(FlowState.Play, flow.State);
        Assert.False(flow.IsPaused);
        // The next absence has its full time again.
        Leave(flow, 0.25, 4.9);
        Assert.Equal(FlowState.Play, flow.State);
        Leave(flow, 4.91, 5.02);
        Assert.Equal(FlowState.Attract, flow.State);
    }

    [Theory]
    [InlineData(0.47, true)]
    [InlineData(0.53, false)]
    public void ThePauseEndsAfterHalfASecondInOnePiece(double back, bool isPaused)
    {
        var flow = At(FlowState.Play);
        Run(flow, 2, Here);
        Leave(flow, 0.25, 1.5);
        Run(flow, 0.4, Here);
        flow.Step(Frame, Absent(0.25));
        Run(flow, back, Here);
        Assert.Equal(isPaused, flow.IsPaused);
    }

    [Fact]
    public void EveryPauseGivesHalfASecondAgain()
    {
        var flow = At(FlowState.Play);
        var silent = new FlowInput { TrackerDown = true };
        for (var pause = 0; pause < 2; pause++)
        {
            Run(flow, 2, Here);
            Assert.False(flow.IsPaused);
            Run(flow, 1, silent);
            Run(flow, 0.45, Here);
            Assert.True(flow.IsPaused);
        }
    }

    [Fact]
    public void AFightThatIsOverCountsEvenWhenThePlayerLeavesInThatMoment()
    {
        var flow = At(FlowState.Play);
        Run(flow, 2, Here);
        Leave(flow, 0.25, 0.99);
        flow.Step(Frame, Absent(1.0) with { ScreenDone = true });
        Assert.Equal(FlowState.Results, flow.State);
    }

    /// <summary>Staff skip from an attract screen that stood there for long: the visit must not end at once.</summary>
    [Fact]
    public void ASkipAfterALongAttractGivesTheNewScreenItsTime()
    {
        var flow = At(FlowState.Attract);
        Run(flow, 60, Absent(60));
        flow.Step(Frame, Absent(60) with { StaffSkip = true });
        Assert.Equal(FlowState.Tutorial, flow.State);
        Assert.Equal(5, Run(flow, 20, Absent(60)), 2.5 * Frame);
        Assert.Equal(FlowState.Attract, flow.State);
    }

    /// <summary>The arm went down during the results. That time does not count for the initials.</summary>
    [Fact]
    public void TheInitialsGiveARestingArmFiveSecondsOfTheirOwn()
    {
        var flow = At(FlowState.Results);
        flow.AsksForInitials = true;
        Run(flow, 6.1, Absent(5));
        Assert.Equal(FlowState.Initials, flow.State);
        Assert.Equal(5, Run(flow, 20, Absent(11)), 2.5 * Frame);
        Assert.Equal(FlowState.Leaderboard, flow.State);
    }
}
