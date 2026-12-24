using System;
using System.Collections.Generic;
using System.Globalization;
using Godot;
using NeonSisters.Core;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>Today's best ten, the last player's own line, and the points of both sisters.</summary>
public partial class LeaderboardScreen : Control
{
    /// <summary>Shown for a session without initials.</summary>
    public const string NoInitials = "···";

    private const float FirstLine = 0.185f;
    private const float LineStep = 0.063f;
    private const int TopSize = 86;
    private const int LineSize = 48;

    private static readonly Color Panel = new(0.078f, 0.063f, 0.102f, 0.72f);

    private IReadOnlyList<SessionRecord> _board = Array.Empty<SessionRecord>();
    private SessionRecord? _own;
    private int _ownRank;
    private string _tally = "";

    /// <param name="log">All sessions.</param>
    /// <param name="own">The session that has just ended, or null.</param>
    /// <param name="day">The day of the board.</param>
    public void ShowBoard(SessionLog log, SessionRecord? own, DateTime day)
    {
        _board = log.Board(day);
        _own = own;
        _ownRank = own == null ? 0 : log.RankOf(own);
        _tally = TallyOf(log, day);
        QueueRedraw();
    }

    /// <summary>"Tansy 120,300  :  98,000 Oda"</summary>
    public static string TallyOf(SessionLog log, DateTime day) =>
        $"Tansy {Points(log.Tally(SisterId.Tansy, day))}   :   {Points(log.Tally(SisterId.Oda, day))} Oda";

    public static string Points(long points) => points.ToString("N0", CultureInfo.InvariantCulture);

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), Panel);
        InkText.Draw(this, At(0.5f, 0.075f), "TODAY'S BEST", 84, HandPictures.Paper, HorizontalAlignment.Center);
        var y = FirstLine;
        for (var place = 0; place < _board.Count; place++)
        {
            var isTop = place < SessionLog.BestCount;
            y += isTop ? LineStep * 0.35f : 0;
            DrawLine(place + 1, _board[place], y, isTop ? TopSize : LineSize);
            y += isTop ? LineStep * 1.15f : LineStep * 0.86f;
        }

        if (_own != null && _ownRank > SessionLog.BoardSize)
        {
            DrawLine(_ownRank, _own, y + LineStep * 0.2f, LineSize);
        }

        InkText.Draw(this, At(0.5f, 0.955f), _tally, 52, HandPictures.Paper, HorizontalAlignment.Center);
    }

    private void DrawLine(int rank, SessionRecord session, float y, int size)
    {
        var color = session == _own ? HandPictures.Lime : HandPictures.Paper;
        InkText.Draw(this, At(0.27f, y), rank.ToString(CultureInfo.InvariantCulture), size, color, HorizontalAlignment.Right);
        InkText.Draw(this, At(0.31f, y), session.Initials ?? NoInitials, size, color);
        InkText.Draw(this, At(0.60f, y), Points(session.Score), size, color, HorizontalAlignment.Right);
        InkText.Draw(this, At(0.64f, y), session.Sister.ToString(), size, color);
    }

    private Vector2 At(float x, float y) => new(x * Size.X, y * Size.Y);
}
