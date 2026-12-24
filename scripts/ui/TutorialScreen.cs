using Godot;
using NeonSisters.Core;

namespace NeonSisters.UI;

/// <summary>Draws the three pictures of the <see cref="TutorialGuide"/>. No words. Simple shapes until build step 13.</summary>
public partial class TutorialScreen : Control
{
    private const float HandSize = 105f;
    private const double BeatSeconds = 1.3;
    private const float CanRadius = 80f;
    private const float TomatoRadius = 150f;
    private const float RingWidth = 16f;

    private static readonly Color Tin = new("8d8478");
    private static readonly Color Alarm = new("ff4f3e");
    private static readonly Color Mint = new("8fe3c7");

    // Used again for every triangle, so drawing makes no garbage.
    private readonly Vector2[] _triangle = new Vector2[3];
    private TutorialGuide? _guide;
    private double _time;

    public void Open(TutorialGuide guide) => _guide = guide;

    public override void _Process(double delta)
    {
        if (Visible)
        {
            _time += delta;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (_guide == null)
        {
            return;
        }

        switch (_guide.Picture)
        {
            case TutorialPicture.HoldStill:
                DrawStillHand(_guide);
                break;
            case TutorialPicture.CloseFist:
                DrawCans(_guide);
                break;
            default:
                DrawTomato(_guide);
                break;
        }

        DrawSteps(_guide);
    }

    private Vector2 At(double x, double y) => new((float)x * Size.X, (float)y * Size.Y);

    private void DrawStillHand(TutorialGuide guide)
    {
        var centre = At(0.5, 0.5);
        var progress = (float)guide.StillProgress;
        HandPictures.Draw(this, centre, HandSize * 1.5f, 1f, HandPictures.Paper.Lerp(HandPictures.Lime, progress));
        DrawRing(centre, HandSize * 3.4f, progress, HandPictures.Lime);
    }

    private void DrawCans(TutorialGuide guide)
    {
        for (var can = 0; can < TutorialGuide.CanCount; can++)
        {
            var centre = At(TutorialGuide.CanX(can), TutorialGuide.CanY);
            DrawLine(new Vector2(centre.X, 0), centre, HandPictures.Ink, 8, true);
            if (guide.IsCanBurst(can))
            {
                DrawStar(centre, CanRadius * 1.5f, HandPictures.Lime);
            }
            else
            {
                var half = new Vector2(CanRadius * 0.75f, CanRadius);
                DrawRect(new Rect2(centre - half - new Vector2(8, 8), 2 * half + new Vector2(16, 16)), HandPictures.Ink);
                DrawRect(new Rect2(centre - half, 2 * half), Tin);
                DrawArc(centre, CanRadius * 1.6f, 0, Mathf.Tau, 48, HandPictures.Lime, 8, true);
            }
        }

        DrawChange(fromOpenness: 1f, toOpenness: 0f);
    }

    private void DrawTomato(TutorialGuide guide)
    {
        var centre = At(0.5, 0.40);
        var flight = (float)guide.TomatoProgress;
        if (guide.IsSolved)
        {
            DrawStar(centre, TomatoRadius, Alarm);
            DrawArc(centre + new Vector2(0, 40), TomatoRadius * 1.5f, Mathf.Pi, Mathf.Tau, 48, Mint, 40, true);
        }
        else if (flight < 1f)
        {
            var radius = Mathf.Lerp(18f, TomatoRadius * 0.62f, flight * flight);
            DrawCircle(centre, radius + 7, HandPictures.Ink);
            DrawCircle(centre, radius, Alarm);
            DrawArc(centre, Mathf.Lerp(2f, 1f, flight) * TomatoRadius, 0, Mathf.Tau, 64, Alarm, RingWidth, true);
        }

        DrawChange(fromOpenness: 0f, toOpenness: 1f);
    }

    /// <summary>Before, an arrow, after. The hand that is asked for beats.</summary>
    private void DrawChange(float fromOpenness, float toOpenness)
    {
        var beat = 1f + 0.12f * Mathf.Sin((float)(_time / BeatSeconds) * Mathf.Tau);
        HandPictures.Draw(this, At(0.37, 0.77), HandSize * 0.7f, fromOpenness, Tin);
        var tip = At(0.5, 0.77);
        DrawLine(At(0.44, 0.77), tip, HandPictures.Paper, 14, true);
        DrawTriangle(tip + new Vector2(0, -28), tip + new Vector2(44, 0), tip + new Vector2(0, 28), HandPictures.Paper);
        HandPictures.Draw(this, At(0.64, 0.77), HandSize * beat, toOpenness, HandPictures.Lime);
    }

    private void DrawTriangle(Vector2 a, Vector2 b, Vector2 c, Color color)
    {
        (_triangle[0], _triangle[1], _triangle[2]) = (a, b, c);
        DrawColoredPolygon(_triangle, color);
    }

    private void DrawSteps(TutorialGuide guide)
    {
        for (var step = 0; step < 3; step++)
        {
            var centre = At(0.5, 0.95) + new Vector2((step - 1) * 60, 0);
            DrawCircle(centre, 17, HandPictures.Ink);
            DrawCircle(centre, 12, step <= (int)guide.Picture ? HandPictures.Lime : Tin);
        }
    }

    private void DrawRing(Vector2 centre, float radius, float progress, Color color)
    {
        var top = -Mathf.Pi / 2;
        DrawArc(centre, radius, 0, Mathf.Tau, 96, HandPictures.Ink, RingWidth + 10, true);
        DrawArc(centre, radius, top, top + Mathf.Tau * progress, 96, color, RingWidth, true);
    }

    private void DrawStar(Vector2 centre, float radius, Color color)
    {
        const int spikes = 9;
        for (var spike = 0; spike < spikes; spike++)
        {
            var way = Vector2.Up.Rotated(Mathf.Tau * spike / spikes);
            var side = way.Orthogonal() * radius * 0.22f;
            DrawTriangle(centre - side, centre + way * radius, centre + side, color);
        }

        DrawCircle(centre, radius * 0.45f, color);
    }
}
