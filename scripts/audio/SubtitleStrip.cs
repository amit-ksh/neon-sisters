using Godot;
using NeonSisters.UI;

namespace NeonSisters.Audio;

/// <summary>What a sister says, on a strip of paper. Booths are loud.</summary>
public partial class SubtitleStrip : Control
{
    /// <summary>The words stay a little longer than the voice.</summary>
    private const double ReadingSeconds = 0.5;
    private const int TextSize = 46;
    private const float Height = 84f;
    private const float Margin = 96f;

    private string _text = "";
    private SubtitlePlace _place;
    private double _left;

    public void Show(string text, SubtitlePlace place, double seconds)
    {
        (_text, _place, _left) = (text, place, seconds + ReadingSeconds);
        Visible = true;
        QueueRedraw();
    }

    /// <summary>The words go on in another place, because the screen has changed.</summary>
    public void Move(SubtitlePlace place)
    {
        _place = place;
        QueueRedraw();
    }

    public void Clear() => Visible = false;

    public override void _Ready() => Visible = false;

    public override void _Process(double delta)
    {
        _left -= delta;
        if (_left <= 0)
        {
            Visible = false;
        }
    }

    public override void _Draw()
    {
        var width = PaintUi.Words.GetStringSize(_text, HorizontalAlignment.Left, -1, TextSize).X + Margin;
        var middle = _place switch
        {
            SubtitlePlace.TansyInSelect => new Vector2(Size.X * 0.25f, Size.Y - 345),
            SubtitlePlace.OdaInSelect => new Vector2(Size.X * 0.75f, Size.Y - 345),
            SubtitlePlace.Results => new Vector2(28 + width / 2, Size.Y - 62),
            SubtitlePlace.Answer => new Vector2(Size.X - 28 - width / 2, Size.Y - 62),
            _ => new Vector2(28 + width / 2, Size.Y - 62)
        };
        PaintUi.Strip(this, middle, new Vector2(width, Height), PaintUi.Paper, (int)_place);
        PaintUi.Write(this, PaintUi.Words, middle, _text, TextSize, PaintUi.Ink, HorizontalAlignment.Center);
    }
}
