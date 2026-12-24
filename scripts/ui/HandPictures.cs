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

    private static readonly Texture2D Sheet = PaintMaterials.Picture("ui/hands.png");

    /// <param name="canvas">Draws only while it is being drawn.</param>
    /// <param name="centre">Middle of the picture.</param>
    /// <param name="size">Its height in pixels.</param>
    /// <param name="picture">Which hand.</param>
    /// <param name="color">Of the paint.</param>
    public static void Draw(CanvasItem canvas, Vector2 centre, float size, HandPicture picture, Color color) =>
        canvas.DrawTextureRectRegion(Sheet, new Rect2(centre - Vector2.One * size / 2, size, size), new Rect2((int)picture * CellSize, 0, CellSize, CellSize), color);
}
