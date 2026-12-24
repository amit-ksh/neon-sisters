using Godot;

namespace NeonSisters.UI;

/// <summary>Draws a line of text with an ink edge, for screens that paint their lists themselves.</summary>
public static class InkText
{
    private const float EdgeShare = 0.16f;

    public static Font Font => ThemeDB.FallbackFont;

    /// <param name="canvas">Draws only while it is being drawn.</param>
    /// <param name="place">Middle of the line's height, at its left end, middle or right end.</param>
    /// <param name="text">One line.</param>
    /// <param name="size">Font size in pixels.</param>
    /// <param name="color">Fill.</param>
    /// <param name="align">Which end of the text is at the place.</param>
    public static void Draw(CanvasItem canvas, Vector2 place, string text, int size, Color color, HorizontalAlignment align = HorizontalAlignment.Left)
    {
        var width = Font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        var left = align switch
        {
            HorizontalAlignment.Center => width / 2,
            HorizontalAlignment.Right => width,
            _ => 0
        };
        var start = place + new Vector2(-left, (Font.GetAscent(size) - Font.GetDescent(size)) / 2);
        canvas.DrawStringOutline(Font, start, text, HorizontalAlignment.Left, -1, size, (int)(size * EdgeShare), HandPictures.Ink);
        canvas.DrawString(Font, start, text, HorizontalAlignment.Left, -1, size, color);
    }
}
