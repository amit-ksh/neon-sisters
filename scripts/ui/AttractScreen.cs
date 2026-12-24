using System;
using System.Linq;
using Godot;
using NeonSisters.Core;
using NeonSisters.Fx;

namespace NeonSisters.UI;

/// <summary>
/// The logo above the fight, and a big hand that opens and closes: "raise your open hand". The ring round it fills while
/// a palm is held up. A mouse is on its left, away from the scores, when no hand tracker is running. Today's best three are on the right.
/// </summary>
public partial class AttractScreen : Control
{
    private const float HandSize = 330f;
    private const float RingRadius = 205f;
    private const float MouseSize = 230f;
    private const double BeatSeconds = 2.4;
    private const float LogoWidth = 860f;
    private const int ScoreSize = 86;
    private const int TallySize = 50;

    private readonly BrushMark _ring = new() { Name = "Ring", IsRing = true };
    private readonly Texture2D _logo = PaintMaterials.Picture("ui/logo.png");
    private bool _hasTracker = true;
    private double _time;
    private double _progress;
    // Written once, because the screen is drawn often.
    private (string Name, string Points)[] _best = [];
    private string _tally = "";

    private Vector2 HandPlace => new(Size.X / 2, Size.Y - 330);

    public override void _Ready() => AddChild(_ring);

    /// <summary>Today's best three and the points of both sisters. Nothing on an empty board.</summary>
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
        _hasTracker = hasTracker;
        _progress = palmProgress;
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        _time += delta;
        _ring.Visible = _progress > 0;
        _ring.Amount = (float)_progress;
        _ring.Surround(HandPlace, RingRadius);
        QueueRedraw();
    }

    public override void _Draw()
    {
        var logo = new Vector2(LogoWidth, LogoWidth * _logo.GetHeight() / _logo.GetWidth());
        DrawTextureRect(_logo, new Rect2(new Vector2((Size.X - logo.X) / 2, 18), logo), false);
        DrawScores();
        // Mostly open, because the open palm is what starts a visit.
        var isOpen = _progress > 0 || _time % BeatSeconds < BeatSeconds * 0.72;
        HandPictures.Draw(this, HandPlace, HandSize, isOpen ? HandPicture.Open : HandPicture.Fist, PaintUi.Paper);
        if (!_hasTracker)
        {
            HandPictures.Draw(this, HandPlace + new Vector2(-330, 30), MouseSize, HandPicture.Mouse, PaintUi.Lime);
        }

        var hint = new Vector2(Size.X / 2, Size.Y - 80);
        PaintUi.Strip(this, hint, new Vector2(700, 116), PaintUi.Lime);
        PaintUi.Write(this, PaintUi.Words, hint, "Raise your open hand", 72, PaintUi.Ink, HorizontalAlignment.Center);
    }

    private void DrawScores()
    {
        if (_best.Length == 0)
        {
            return;
        }

        var place = new Rect2(Size.X - 660, Size.Y - 560, 630, 116);
        for (var number = 0; number < _best.Length; number++)
        {
            PaintUi.Strip(this, place, PaintUi.Paper, number + 1);
            var middle = place.GetCenter().Y;
            PaintUi.Write(this, PaintUi.Words, new Vector2(place.Position.X + 36, middle), _best[number].Name, ScoreSize, PaintUi.Ink);
            PaintUi.Write(this, PaintUi.Words, new Vector2(place.End.X - 36, middle), _best[number].Points, ScoreSize, PaintUi.Ink, HorizontalAlignment.Right);
            place.Position += new Vector2(0, 122);
        }

        PaintUi.Write(this, PaintUi.Words, new Vector2(place.GetCenter().X, place.Position.Y + 40), _tally, TallySize, PaintUi.Paper, HorizontalAlignment.Center, 14);
    }
}
