using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>A strip of paper with the name below each sister. The one the player points at lights up.</summary>
public partial class SelectScreen : Control
{
    private const float HintSize = 120f;

    private SisterId? _chosen;
    private bool _hasTracker = true;

    /// <param name="chosen">The one the player points at.</param>
    /// <param name="hasTracker">The hand tracker sends packets. Without it the mouse is explained.</param>
    public void ShowChoice(SisterId? chosen, bool hasTracker)
    {
        if (_chosen != chosen || _hasTracker != hasTracker)
        {
            (_chosen, _hasTracker) = (chosen, hasTracker);
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        DrawName(SisterId.Tansy, 0.25f, "TANSY", "rivets and jam jars");
        DrawName(SisterId.Oda, 0.75f, "ODA", "one bell, one swing");
        var hint = new Vector2(Size.X / 2, 84);
        PaintUi.Strip(this, hint, new Vector2(1010, 112), PaintUi.Paper, 2);
        PaintUi.Write(this, PaintUi.Words, hint + new Vector2(-44, 0), _hasTracker ? "Point at a sister, then hold your fist" : "Point at a sister, then click", 60, PaintUi.Ink, HorizontalAlignment.Center);
        if (_hasTracker)
        {
            HandPictures.Draw(this, hint + new Vector2(440, 4), HintSize, HandPicture.Fist, PaintUi.Lime);
        }
        else
        {
            HandPictures.DrawMouse(this, hint + new Vector2(440, 4), HintSize, HandPicture.Fist, PaintUi.OldPaper, PaintUi.Lime);
        }
    }

    private void DrawName(SisterId sister, float x, string name, string style)
    {
        var isChosen = _chosen == sister;
        var place = new Vector2(Size.X * x, Size.Y - 190);
        PaintUi.Strip(this, place + new Vector2(0, 112), new Vector2(520, 92), isChosen ? PaintUi.Paper : PaintUi.OldPaper, 3);
        PaintUi.Write(this, PaintUi.Words, place + new Vector2(0, 112), style, 50, PaintUi.Ink, HorizontalAlignment.Center);
        PaintUi.Strip(this, place, isChosen ? new Vector2(640, 178) : new Vector2(540, 152), isChosen ? PaintUi.Lime : PaintUi.OldPaper, (int)sister);
        PaintUi.Write(this, PaintUi.Numbers, place, name, isChosen ? 128 : 108, PaintUi.Ink, HorizontalAlignment.Center);
    }
}
