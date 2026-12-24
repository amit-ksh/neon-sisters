using System;
using System.Collections.Generic;
using System.Linq;
using NeonSisters.Gameplay;

namespace NeonSisters.Core;

/// <summary>
/// All finished sessions, and what the screens need from them: today's board, a rank, the best three and the sister
/// tally (docs/BOOTH.md section 6). A new day starts with an empty board by itself.
/// </summary>
public sealed class SessionLog
{
    public const int BoardSize = 10;
    public const int BestCount = 3;

    /// <summary>Older sessions are forgotten.</summary>
    public const int MaximumSessions = 5000;

    private readonly List<SessionRecord> _sessions = [];

    /// <summary>Oldest first.</summary>
    public IReadOnlyList<SessionRecord> Sessions => _sessions;

    public void Load(IEnumerable<SessionRecord> sessions)
    {
        _sessions.Clear();
        _sessions.AddRange(sessions);
        Trim();
    }

    /// <summary>Puts sessions from before in front of those of this run.</summary>
    public void AddEarlier(IEnumerable<SessionRecord> sessions)
    {
        _sessions.InsertRange(0, sessions);
        Trim();
    }

    public void Add(SessionRecord session)
    {
        _sessions.Add(session);
        Trim();
    }

    /// <summary>Signs a session that is in the list already. Returns the signed one.</summary>
    public SessionRecord Sign(SessionRecord session, string initials)
    {
        var signed = session with { Initials = initials };
        var index = _sessions.LastIndexOf(session);
        if (index >= 0)
        {
            _sessions[index] = signed;
        }

        return signed;
    }

    public void Clear() => _sessions.Clear();

    /// <summary>The best sessions of a day. With equal scores the earlier one is higher.</summary>
    public IReadOnlyList<SessionRecord> Board(DateTime day, int size = BoardSize) => Ranked(day).Take(size).ToArray();

    /// <summary>1 for the best session of its day.</summary>
    public int RankOf(SessionRecord session) => Ranked(session.At).TakeWhile(other => other != session).Count() + 1;

    public bool IsOnBoard(SessionRecord session) => RankOf(session) <= BoardSize;

    /// <summary>All points of a sister on a day.</summary>
    public long Tally(SisterId sister, DateTime day) => On(day).Where(session => session.Sister == sister).Sum(session => (long)session.Score);

    /// <summary>How often a sister was played on a day.</summary>
    public int Plays(SisterId sister, DateTime day) => On(day).Count(session => session.Sister == sister);

    private IEnumerable<SessionRecord> On(DateTime day) => _sessions.Where(session => session.At.Date == day.Date);

    // The sort is stable and the list is in order of time.
    private IEnumerable<SessionRecord> Ranked(DateTime day) => On(day).OrderByDescending(session => session.Score);

    private void Trim() => _sessions.RemoveRange(0, Math.Max(0, _sessions.Count - MaximumSessions));
}
