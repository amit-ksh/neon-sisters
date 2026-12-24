using System;
using System.Linq;
using Godot;
using NeonSisters.Core;

namespace NeonSisters.UI;

/// <summary>
/// The logo, and a big hand that opens and closes: "raise your open hand". The ring round it fills while a palm is held
/// up. The mouse hint shows when no hand tracker is running.
/// </summary>
public partial class AttractScreen : Control
{
    private const float HandSize = 92f;
    private const float RingRadius = 215f;
    private const float RingWidth = 18f;
    private const double BeatSeconds = 2.4;
    private const int ScoreSize = 86;
    private const int TallySize = 52;

    private Control? _mouseHint;
    private double _time;
    private double _progress;
    // Written once, because the screen is drawn in every frame.
    private (string Name, string Points)[] _best = [];
    private string _tally = "";

    public override void _Ready() => _mouseHint = GetNode<Control>("%MouseHint");

    /// <summary>Today's best three on the left, the points of both sisters below. Nothing on an empty board.</summary>
    public void ShowScores(SessionLog log, DateTime day)
    {
        _best = [.. log.Board(day, SessionLog.BestCount).Select(static (session, place) =>
            ($"{place + 1}  {session.Initials ?? LeaderboardScreen.NoInitials}", LeaderboardScreen.Points(session.Score)))];
        _tally = _best.Length > 0 ? LeaderboardScreen.TallyOf(log, day) : "";
    }

    /// <param name="hasTracker">The hand tracker sends packets.</param>
    /// <param name="palmProgress">0 to 1 while somebody holds a palm up.</param>
    public void ShowHints(bool hasTracker, double palmProgress)
    {
        _mouseHint!.Visible = !hasTracker;
        _progress = palmProgress;
    }

    public override void _Process(double delta)
    {
        if (Visible)
        {
            _time += delta;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawScores();
        var centre = new Vector2(Size.X / 2, Size.Y * 0.70f);
        // Mostly open, because the open palm is what starts a visit.
        var openness = _progress > 0 ? 1f : Mathf.Clamp(1.1f + 1.2f * Mathf.Sin((float)(_time / BeatSeconds) * Mathf.Tau), 0f, 1f);
        HandPictures.Draw(this, centre, HandSize, openness, HandPictures.Paper);
        if (_progress > 0)
        {
            var top = -Mathf.Pi / 2;
            DrawArc(centre, RingRadius, 0, Mathf.Tau, 64, HandPictures.Ink, RingWidth + 10, true);
            DrawArc(centre, RingRadius, top, top + Mathf.Tau * (float)_progress, 64, HandPictures.Lime, RingWidth, true);
        }
    }

    private void DrawScores()
    {
        for (var place = 0; place < _best.Length; place++)
        {
            var y = Size.Y * (0.60f + 0.095f * place);
            InkText.Draw(this, new Vector2(Size.X * 0.03f, y), _best[place].Name, ScoreSize, HandPictures.Paper);
            InkText.Draw(this, new Vector2(Size.X * 0.36f, y), _best[place].Points, ScoreSize, HandPictures.Lime, HorizontalAlignment.Right);
        }

        InkText.Draw(this, new Vector2(Size.X * 0.5f, Size.Y * 0.955f), _tally, TallySize, HandPictures.Paper, HorizontalAlignment.Center);
    }
}
