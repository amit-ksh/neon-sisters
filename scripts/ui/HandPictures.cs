using Godot;
using NeonSisters.Fx;

namespace NeonSisters.UI;

/// <summary>The pictures of assets/ui/hands.png, from left to right.</summary>
public enum HandPicture
{
    Open,
    Fist,
    Victory,
    Mouse
}

/// <summary>The hands of the wordless hints, as ink drawings.</summary>
public static class HandPictures
{
    private const float CellSize = 512;

    /// <summary>The left button of the mouse in the sheet. The right one is its neighbour.</summary>
    private static readonly Rect2 LeftButton = new(1660, 126, 132, 146);

    private static readonly Texture2D Sheet = PaintMaterials.Picture("ui/hands.png");

    /// <param name="canvas">Draws only while it is being drawn.</param>
    /// <param name="centre">Middle of the picture.</param>
    /// <param name="size">Its height in pixels.</param>
    /// <param name="picture">Which hand.</param>
    /// <param name="color">Of the paint.</param>
    public static void Draw(CanvasItem canvas, Vector2 centre, float size, HandPicture picture, Color color) =>
        canvas.DrawTextureRectRegion(Sheet, new Rect2(centre - Vector2.One * size / 2, size, size), new Rect2((int)picture * CellSize, 0, CellSize, CellSize), color);

    /// <summary>What a mouse does instead of the hand: the fist is its left button, the open palm its right one.</summary>
    /// <param name="canvas">Draws only while it is being drawn.</param>
    /// <param name="centre">Middle of the picture.</param>
    /// <param name="size">Its height in pixels.</param>
    /// <param name="hand">The hand it stands for.</param>
    /// <param name="paint">Of the mouse.</param>
    /// <param name="button">Of the button to press.</param>
    public static void DrawMouse(CanvasItem canvas, Vector2 centre, float size, HandPicture hand, Color paint, Color button)
    {
        Draw(canvas, centre, size, HandPicture.Mouse, paint);
        var source = LeftButton;
        if (hand == HandPicture.Open)
        {
            source.Position += new Vector2(source.Size.X, 0);
        }

        var scale = size / CellSize;
        var corner = centre - Vector2.One * size / 2 + (source.Position - new Vector2((int)HandPicture.Mouse * CellSize, 0)) * scale;
        canvas.DrawTextureRectRegion(Sheet, new Rect2(corner, source.Size * scale), source, button);
    }
}
