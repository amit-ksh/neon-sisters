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

    private const float FirstLine = 0.18f;
    private const float LineStep = 0.0615f;
    private const int TopSize = 86;
    private const int LineSize = 52;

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
        DrawRect(new Rect2(Vector2.Zero, Size), PaintUi.Shade);
        PaintUi.Panel(this, new Rect2(At(0.18f, 0.012f), At(0.64f, 0.9f)));
        PaintUi.Write(this, PaintUi.Numbers, At(0.5f, 0.093f), "TODAY'S BEST", 88, PaintUi.Ink, HorizontalAlignment.Center);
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

        PaintUi.Write(this, PaintUi.Words, At(0.5f, 0.95f), _tally, 60, PaintUi.Paper, HorizontalAlignment.Center, 16);
    }

    private void DrawLine(int rank, SessionRecord session, float y, int size)
    {
        if (session == _own)
        {
            PaintUi.Strip(this, At(0.5f, y), new Vector2(Size.X * 0.60f, size * 1.3f), PaintUi.Lime, rank);
        }

        PaintUi.Write(this, PaintUi.Words, At(0.27f, y), rank.ToString(CultureInfo.InvariantCulture), size, PaintUi.Ink, HorizontalAlignment.Right);
        PaintUi.Write(this, PaintUi.Words, At(0.31f, y), session.Initials ?? NoInitials, size, PaintUi.Ink);
        PaintUi.Write(this, PaintUi.Words, At(0.61f, y), Points(session.Score), size, PaintUi.Ink, HorizontalAlignment.Right);
        PaintUi.Write(this, PaintUi.Words, At(0.65f, y), session.Sister.ToString(), size, PaintUi.Ink);
    }

    private Vector2 At(float x, float y) => new(x * Size.X, y * Size.Y);
}
