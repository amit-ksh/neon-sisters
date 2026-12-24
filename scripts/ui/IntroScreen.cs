using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>The name of the chosen sister beside her.</summary>
public partial class IntroScreen : Control
{
    private string _name = "";

    public void ShowSister(SisterId sister)
    {
        _name = sister == SisterId.Tansy ? "TANSY QUILL" : "ODA QUILL";
        QueueRedraw();
    }

    public override void _Draw()
    {
        var place = new Vector2(Size.X * 0.65f, Size.Y * 0.66f);
        DrawSetTransform(place, -0.035f);
        PaintUi.Strip(this, Vector2.Zero, new Vector2(1120, 220), PaintUi.Paper, 1);
        PaintUi.Write(this, PaintUi.Numbers, Vector2.Zero, _name, 140, PaintUi.Ink, HorizontalAlignment.Center);
        DrawSetTransform(Vector2.Zero);
    }
}
