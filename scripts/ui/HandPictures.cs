using Godot;

namespace NeonSisters.UI;

/// <summary>
/// Draws the hands of the wordless hints: an open palm, a fist, and everything in between. Simple shapes until build
/// step 13 paints them.
/// </summary>
public static class HandPictures
{
    public static readonly Color Paper = new("f3e6c8");
    public static readonly Color Lime = new("b7f03a");
    public static readonly Color Ink = new("14101a");

    private const int FingerCount = 4;
    private const float InkShare = 0.07f;

    /// <param name="canvas">Draws only while it is being drawn.</param>
    /// <param name="centre">Middle of the palm.</param>
    /// <param name="size">Half the width of the palm, in pixels.</param>
    /// <param name="openness">1 = open palm, 0 = fist.</param>
    /// <param name="color">Fill.</param>
    public static void Draw(CanvasItem canvas, Vector2 centre, float size, float openness, Color color)
    {
        // First everything a little bigger in ink, then the fill on top: one outline round the whole hand.
        DrawShape(canvas, centre, size, openness, InkShare * size, Ink);
        DrawShape(canvas, centre, size, openness, 0, color);
        DrawFolds(canvas, centre, size, openness);
    }

    private static void DrawShape(CanvasItem canvas, Vector2 centre, float size, float openness, float edge, Color color)
    {
        canvas.DrawCircle(centre + new Vector2(0, size * 0.15f), size * 0.92f + edge, color);
        for (var finger = 0; finger < FingerCount; finger++)
        {
            var (root, tip, width) = Finger(centre, size, openness, finger);
            DrawCapsule(canvas, root, tip, width + edge, color);
        }

        var thumb = centre + new Vector2(-size * 0.75f, size * 0.35f);
        var folded = centre + new Vector2(size * 0.15f, size * 0.28f);
        var spread = centre + new Vector2(-size * 1.55f, -size * 0.35f);
        DrawCapsule(canvas, thumb, folded.Lerp(spread, openness), size * 0.24f + edge, color);
    }

    /// <summary>The lines between bent fingers, so a fist does not look like a potato.</summary>
    private static void DrawFolds(CanvasItem canvas, Vector2 centre, float size, float openness)
    {
        if (openness > 0.4f)
        {
            return;
        }

        for (var finger = 1; finger < FingerCount; finger++)
        {
            var x = centre.X + (finger - FingerCount / 2f) * size * 0.46f;
            canvas.DrawLine(new Vector2(x, centre.Y - size * 0.85f), new Vector2(x, centre.Y - size * 0.1f), Ink, size * InkShare, true);
        }
    }

    private static (Vector2 Root, Vector2 Tip, float Width) Finger(Vector2 centre, float size, float openness, int finger)
    {
        var side = finger - (FingerCount - 1) / 2f;
        var root = centre + new Vector2(side * size * 0.46f, -size * 0.45f);
        var length = size * (finger is 1 or 2 ? 1.45f : 1.2f);
        var way = Vector2.Up.Rotated(side * 0.14f * openness) * length;
        return (root, root + way * Mathf.Lerp(0.08f, 1f, openness), size * 0.23f);
    }

    private static void DrawCapsule(CanvasItem canvas, Vector2 from, Vector2 to, float radius, Color color)
    {
        canvas.DrawLine(from, to, color, 2 * radius, true);
        canvas.DrawCircle(from, radius, color);
        canvas.DrawCircle(to, radius, color);
    }
}
