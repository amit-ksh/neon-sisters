using Godot;

namespace NeonSisters.UI;

/// <summary>A strip of torn paper with one line of text on it, for the display of the fight.</summary>
public partial class PaperStrip : Control
{
    private string _text = "";

    [Export] public Color Color { get; set; } = PaintUi.Paper;
    [Export] public int Number { get; set; }
    [Export] public int TextSize { get; set; } = 88;
    [Export] public bool IsNumber { get; set; } = true;

    public string Text
    {
        get => _text;
        set
        {
            if (_text != value)
            {
                _text = value;
                QueueRedraw();
            }
        }
    }

    public override void _Draw()
    {
        PaintUi.Strip(this, new Rect2(Vector2.Zero, Size), Color, Number);
        PaintUi.Write(this, IsNumber ? PaintUi.Numbers : PaintUi.Words, Size / 2, _text, TextSize, PaintUi.Ink, HorizontalAlignment.Center);
    }
}
