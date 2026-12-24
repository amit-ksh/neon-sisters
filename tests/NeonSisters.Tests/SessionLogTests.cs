using System;
using System.Linq;
using NeonSisters.Core;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class SessionLogTests
{
    private static readonly DateTime Today = new(2027, 3, 5, 10, 0, 0);
    private readonly SessionLog _log = new();

    private SessionRecord Play(int score, SisterId sister = SisterId.Tansy, double minutes = 0, string? initials = null)
    {
        var session = new SessionRecord(score, sister, SessionOutcome.TimeUp, Today.AddMinutes(minutes), initials);
        _log.Add(session);
        return session;
    }

    [Fact]
    public void TheBoardShowsTheBestTenOfToday()
    {
        for (var visit = 0; visit < 14; visit++)
        {
            Play(1000 * (visit * 5 % 14), minutes: visit);
        }

        Assert.Equal(Enumerable.Range(4, 10).Reverse().Select(place => place * 1000), _log.Board(Today).Select(session => session.Score));
        Assert.Equal([13000, 12000, 11000], _log.Board(Today, SessionLog.BestCount).Select(session => session.Score));
    }

    [Fact]
    public void WithEqualScoresTheEarlierOneIsHigher()
    {
        var first = Play(500, minutes: 1);
        var second = Play(500, minutes: 2);
        Assert.Equal((1, 2), (_log.RankOf(first), _log.RankOf(second)));
        for (var visit = 0; visit < 8; visit++)
        {
            Play(900, minutes: 3 + visit);
        }

        // Ten are on the board, and the last has 500 points: a tie does not get in.
        Assert.True(_log.IsOnBoard(second));
        var tie = Play(500, minutes: 20);
        Assert.Equal(11, _log.RankOf(tie));
        Assert.False(_log.IsOnBoard(tie));
        Assert.True(_log.IsOnBoard(Play(501, minutes: 21)));
        Assert.False(_log.IsOnBoard(second));
    }

    [Fact]
    public void ANewDayStartsWithAnEmptyBoard()
    {
        Play(9000, SisterId.Oda, 13 * 60 + 59);
        var next = Play(100, SisterId.Oda, 14 * 60);
        Assert.Equal([9000], _log.Board(Today).Select(session => session.Score));
        Assert.Equal([100], _log.Board(next.At).Select(session => session.Score));
        Assert.Equal(1, _log.RankOf(next));
        Assert.Empty(_log.Board(Today.AddDays(2)));
        Assert.Equal(100, _log.Tally(SisterId.Oda, next.At));
        Assert.Equal(1, _log.Plays(SisterId.Oda, next.At));
    }

    [Fact]
    public void TheTallyAddsUpEverySessionOfASister()
    {
        for (var visit = 0; visit < 12; visit++)
        {
            Play(int.MaxValue, SisterId.Oda, visit);
        }

        Play(300);
        Play(40);
        Assert.Equal((340L, 12L * int.MaxValue), (_log.Tally(SisterId.Tansy, Today), _log.Tally(SisterId.Oda, Today)));
        Assert.Equal((2, 12), (_log.Plays(SisterId.Tansy, Today), _log.Plays(SisterId.Oda, Today)));
    }

    [Fact]
    public void ASignedSessionKeepsItsPlace()
    {
        Play(300);
        var own = Play(200, SisterId.Oda, 1);
        Play(100, minutes: 2);
        var signed = _log.Sign(own, "ODA");
        Assert.Equal(own with { Initials = "ODA" }, signed);
        Assert.Equal(2, _log.RankOf(signed));
        Assert.Equal([null, "ODA", null], _log.Sessions.Select(session => session.Initials));
        // Emptied by the staff meanwhile: nothing comes back.
        _log.Clear();
        _log.Sign(signed, "XYZ");
        Assert.Empty(_log.Sessions);
    }

    [Fact]
    public void OfTwoEqualSessionsTheNewerOneIsSigned()
    {
        Play(100);
        _log.Sign(Play(100), "NEW");
        Assert.Equal([null, "NEW"], _log.Sessions.Select(session => session.Initials));
    }

    [Fact]
    public void LoadingReplacesWhatWasThere()
    {
        Play(100);
        _log.Load([new SessionRecord(7, SisterId.Oda, SessionOutcome.TimeUp, Today)]);
        Assert.Equal([7], _log.Sessions.Select(session => session.Score));
    }

    [Fact]
    public void OnlyTheNewestFiveThousandAreKept()
    {
        _log.Load(Enumerable.Range(0, 5003).Select(visit => new SessionRecord(visit, SisterId.Tansy, SessionOutcome.TimeUp, Today)));
        Assert.Equal((5000, 3), (_log.Sessions.Count, _log.Sessions[0].Score));
        Play(1);
        Assert.Equal((5000, 4), (_log.Sessions.Count, _log.Sessions[0].Score));
    }
}
