using System;
using Godot;
using NeonSisters.Fx;

namespace NeonSisters.UI;

/// <summary>The painted parts every screen is made of: fonts, torn paper and small pictures (tools/art/interface.py).</summary>
public static class PaintUi
{
    public static readonly Color Paper = new("f3e6c8");
    public static readonly Color Lime = new("b7f03a");
    public static readonly Color Ink = new("14101a");
    public static readonly Color Alarm = new("ff4f3e");
    public static readonly Color Brass = new("f0a038");

    /// <summary>Paper that is not meant right now.</summary>
    public static readonly Color OldPaper = new("a39a88");

    /// <summary>Laid over the fight, so that lists can be read.</summary>
    public static readonly Color Shade = new(0.078f, 0.063f, 0.102f, 0.62f);

    private const int StripCount = 4;
    private const float StripWidth = 1024;
    private const float StripHeight = 192;
    private const float StripEnd = 90;
    private const float PanelSize = 768;
    private const float PanelRim = 110;

    private static readonly Texture2D Strips = PaintMaterials.Picture("ui/strips.png");
    private static readonly StyleBoxTexture PanelBox = MakePanel();

    // Used again for every strip, so drawing makes no garbage.
    private static readonly Vector2[] Corners = new Vector2[4];
    private static readonly Vector2[] Places = new Vector2[4];
    private static readonly Color[] Tints = new Color[4];

    /// <summary>For words.</summary>
    public static Font Words { get; } = GD.Load<Font>("res://assets/fonts/CaveatBrush-Regular.ttf");

    /// <summary>For big numbers and titles.</summary>
    public static Font Numbers { get; } = GD.Load<Font>("res://assets/fonts/RubikWetPaint-Regular.ttf");

    /// <summary>A strip of torn paper. Its ends keep their shape, however long it is.</summary>
    /// <param name="canvas">Draws only while it is being drawn.</param>
    /// <param name="place">Where it goes.</param>
    /// <param name="color">Of the paper.</param>
    /// <param name="number">Strips with different numbers are torn differently.</param>
    public static void Strip(CanvasItem canvas, Rect2 place, Color color, int number = 0)
    {
        var top = Mathf.PosMod(number, StripCount) * StripHeight;
        var scale = place.Size.Y / StripHeight;
        if (place.Size.X < StripWidth * scale)
        {
            ShortStrip(canvas, place, color, top, scale);
            return;
        }

        var end = StripEnd * scale;
        canvas.DrawTextureRectRegion(Strips, new Rect2(place.Position, end, place.Size.Y), new Rect2(0, top, StripEnd, StripHeight), color);
        canvas.DrawTextureRectRegion(Strips, new Rect2(place.Position + new Vector2(end, 0), place.Size.X - 2 * end, place.Size.Y), new Rect2(StripEnd, top, StripWidth - 2 * StripEnd, StripHeight), color);
        canvas.DrawTextureRectRegion(Strips, new Rect2(place.End.X - end, place.Position.Y, end, place.Size.Y), new Rect2(StripWidth - StripEnd, top, StripEnd, StripHeight), color);
    }

    /// <summary>The left part of the picture, and the right part fading in over it, so that no cut is seen.</summary>
    private static void ShortStrip(CanvasItem canvas, Rect2 place, Color color, float top, float scale)
    {
        var fade = place.Size.X * 0.15f;
        var left = place.Size.X / 2 + fade;
        canvas.DrawTextureRectRegion(Strips, new Rect2(place.Position, left, place.Size.Y), new Rect2(0, top, left / scale, StripHeight), color);
        Span<float> from = [place.End.X - left, place.Position.X + left, place.End.X];
        for (var part = 0; part < 2; part++)
        {
            for (var corner = 0; corner < 4; corner++)
            {
                var x = from[part + (corner is 1 or 2 ? 1 : 0)];
                var y = corner / 2;
                Corners[corner] = new Vector2(x, place.Position.Y + y * place.Size.Y);
                Places[corner] = new Vector2((StripWidth - (place.End.X - x) / scale) / Strips.GetWidth(), (top + y * StripHeight) / Strips.GetHeight());
                Tints[corner] = part == 0 && corner % 3 == 0 ? color with { A = 0 } : color;
            }

            canvas.DrawPolygon(Corners, Tints, Places, Strips);
        }
    }

    /// <summary>A strip with its middle at a place.</summary>
    public static void Strip(CanvasItem canvas, Vector2 middle, Vector2 size, Color color, int number = 0) => Strip(canvas, new Rect2(middle - size / 2, size), color, number);

    /// <summary>A sheet of paper.</summary>
    public static void Panel(CanvasItem canvas, Rect2 place) => canvas.DrawStyleBox(PanelBox, place);

    /// <summary>One line of text on paper, or straight on the picture with an ink edge.</summary>
    /// <param name="canvas">Draws only while it is being drawn.</param>
    /// <param name="font"><see cref="Words"/> or <see cref="Numbers"/>.</param>
    /// <param name="place">Middle of the height of the letters, at the left end, the middle or the right end of the line.</param>
    /// <param name="text">One line.</param>
    /// <param name="size">Pixels.</param>
    /// <param name="color">Of the letters.</param>
    /// <param name="align">Which end of the text is at the place.</param>
    /// <param name="edge">Width of the ink edge.</param>
    public static void Write(CanvasItem canvas, Font font, Vector2 place, string text, int size, Color color, HorizontalAlignment align = HorizontalAlignment.Left, int edge = 0)
    {
        var width = font.GetStringSize(text, HorizontalAlignment.Left, -1, size).X;
        var left = align switch
        {
            HorizontalAlignment.Center => width / 2,
            HorizontalAlignment.Right => width,
            _ => 0
        };
        var start = place + new Vector2(-left, (font.GetAscent(size) - font.GetDescent(size)) / 2);
        if (edge > 0)
        {
            canvas.DrawStringOutline(font, start, text, HorizontalAlignment.Left, -1, size, edge, Ink);
        }

        canvas.DrawString(font, start, text, HorizontalAlignment.Left, -1, size, color);
    }

    private static StyleBoxTexture MakePanel()
    {
        var box = new StyleBoxTexture { Texture = PaintMaterials.Picture("ui/panel.png"), RegionRect = new Rect2(0, 0, PanelSize, PanelSize), ModulateColor = Paper };
        box.SetTextureMarginAll(PanelRim);
        return box;
    }
}
