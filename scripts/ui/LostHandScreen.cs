using Godot;

namespace NeonSisters.UI;

/// <summary>Covers the picture while the player is missing: an open hand, and a ring round it that runs empty.</summary>
public partial class LostHandScreen : Control
{
    private const float RingRadius = 235f;
    private const float HandSize = 340f;

    private readonly BrushMark _ring = new() { Name = "Ring", IsRing = true };

    public override void _Ready() => AddChild(_ring);

    public void ShowPatience(bool isMissing, double patienceLeft)
    {
        Visible = isMissing;
        if (isMissing)
        {
            _ring.Amount = (float)patienceLeft;
            _ring.Surround(new Vector2(Size.X / 2, Size.Y * 0.44f), RingRadius);
        }
    }

    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), PaintUi.Shade);
        HandPictures.Draw(this, new Vector2(Size.X / 2, Size.Y * 0.44f), HandSize, HandPicture.Open, PaintUi.Lime);
        var hint = new Vector2(Size.X / 2, Size.Y * 0.78f);
        PaintUi.Strip(this, hint, new Vector2(900, 150), PaintUi.Paper, 1);
        PaintUi.Write(this, PaintUi.Words, hint, "Show your open hand", 96, PaintUi.Ink, HorizontalAlignment.Center);
    }
}
