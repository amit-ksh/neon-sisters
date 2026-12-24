using System.Globalization;
using Godot;
using NeonSisters.Core;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>How the fight went, on paper beside the sister.</summary>
public partial class ResultsScreen : Control
{
    private static readonly Vector2 Sheet = new(1140, 600);

    private string _title = "";
    private string _score = "";
    private string _brag = "";
    private string _rank = "";

    /// <param name="result">What happened.</param>
    /// <param name="rank">Place among today's sessions, or 0 when it does not count.</param>
    public void ShowResult(SessionResult result, int rank)
    {
        _title = result.Outcome switch
        {
            SessionOutcome.Victory => "THE BELLS ARE BACK",
            SessionOutcome.KnockedOut => "KNOCKED OUT",
            _ => "SHIFT OVER"
        };
        _score = result.Score.ToString("N0", CultureInfo.InvariantCulture);
        _brag = BragLine.Of(result);
        _rank = rank > 0 ? BragLine.Rank(rank) : "";
        QueueRedraw();
    }

    public override void _Draw()
    {
        var place = new Rect2(Size.X - Sheet.X - 50, (Size.Y - Sheet.Y) / 2, Sheet);
        var middle = place.GetCenter().X;
        PaintUi.Panel(this, place);
        PaintUi.Write(this, PaintUi.Words, new Vector2(middle, place.Position.Y + 118), _title, 108, PaintUi.Ink, HorizontalAlignment.Center);
        PaintUi.Write(this, PaintUi.Numbers, new Vector2(middle, place.Position.Y + 290), _score, 200, PaintUi.Ink, HorizontalAlignment.Center);
        PaintUi.Write(this, PaintUi.Words, new Vector2(middle, place.Position.Y + 452), _brag, 60, PaintUi.Ink, HorizontalAlignment.Center);
        if (_rank.Length > 0)
        {
            var strip = new Vector2(middle, place.End.Y - 14);
            PaintUi.Strip(this, strip, new Vector2(500, 122), PaintUi.Lime, 3);
            PaintUi.Write(this, PaintUi.Words, strip, _rank, 78, PaintUi.Ink, HorizontalAlignment.Center);
        }
    }
}
