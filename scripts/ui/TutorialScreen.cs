using Godot;
using NeonSisters.Core;
using NeonSisters.Fx;

namespace NeonSisters.UI;

/// <summary>Draws the three pictures of the <see cref="TutorialGuide"/>. No words.</summary>
public partial class TutorialScreen : Control
{
    private const double BeatSeconds = 1.3;
    private const float CellSize = 512;
    private const float CanSize = 230f;
    private const float TomatoSize = 330f;
    private const float StillSize = 560f;
    private const double TomatoHeight = 0.34;

    private static readonly Color Mint = new("8fe3c7");

    // Used again for every triangle, so drawing makes no garbage.
    private readonly Vector2[] _triangle = new Vector2[3];
    private readonly BrushMark _ring = new() { Name = "Ring", IsRing = true };
    private readonly Texture2D _things = PaintMaterials.Picture("ui/tutorial.png");
    private TutorialGuide? _guide;
    private bool _hasTracker = true;
    private double _time;

    private enum Thing
    {
        Can,
        BurstCan,
        Tomato,
        Splat
    }

    public void Open(TutorialGuide guide) => _guide = guide;

    /// <summary>Without the hand tracker the pictures show a mouse instead of the hands.</summary>
    public void ShowInput(bool hasTracker) => _hasTracker = hasTracker;

    public override void _Ready()
    {
        AddChild(_ring);
    }

    public override void _Process(double delta)
    {
        if (!Visible || _guide == null)
        {
            return;
        }

        _time += delta;
        _ring.Visible = _guide.Picture == TutorialPicture.HoldStill;
        _ring.Amount = (float)_guide.StillProgress;
        _ring.Surround(At(0.5, 0.48), StillSize * 0.66f);
        QueueRedraw();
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
                HandPictures.Draw(this, At(0.5, 0.48), StillSize, _hasTracker ? HandPicture.Open : HandPicture.Mouse, PaintUi.Paper.Lerp(PaintUi.Lime, (float)_guide.StillProgress));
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

    private void DrawCans(TutorialGuide guide)
    {
        for (var can = 0; can < TutorialGuide.CanCount; can++)
        {
            var centre = At(TutorialGuide.CanX(can), TutorialGuide.CanY);
            if (guide.IsCanBurst(can))
            {
                DrawThing(Thing.BurstCan, centre, CanSize * 1.35f);
                continue;
            }

            DrawLine(new Vector2(centre.X, 0), centre - new Vector2(0, CanSize * 0.35f), PaintUi.Ink, 9, true);
            DrawThing(Thing.Can, centre, CanSize);
        }

        DrawChange(HandPicture.Open, HandPicture.Fist);
    }

    private void DrawTomato(TutorialGuide guide)
    {
        var centre = At(0.5, TomatoHeight);
        var flight = (float)guide.TomatoProgress;
        if (guide.IsSolved)
        {
            DrawThing(Thing.Splat, centre, TomatoSize);
            DrawArc(centre + new Vector2(0, 60), TomatoSize * 0.72f, Mathf.Pi, Mathf.Tau, 48, PaintUi.Ink, 56, true);
            DrawArc(centre + new Vector2(0, 60), TomatoSize * 0.72f, Mathf.Pi, Mathf.Tau, 48, Mint, 42, true);
        }
        else if (flight < 1f)
        {
            DrawThing(Thing.Tomato, centre, Mathf.Lerp(130f, TomatoSize, flight * flight));
            // Closes on it like the ring round an attacker in the fight.
            var radius = Mathf.Lerp(275f, 185f, flight);
            DrawArc(centre, radius, 0, Mathf.Tau, 64, PaintUi.Ink, 20, true);
            DrawArc(centre, radius, 0, Mathf.Tau, 64, PaintUi.Alarm, 11, true);
        }

        DrawChange(HandPicture.Fist, HandPicture.Open);
    }

    private void DrawThing(Thing thing, Vector2 centre, float size) =>
        DrawTextureRectRegion(_things, new Rect2(centre - Vector2.One * size / 2, size, size), new Rect2((int)thing * CellSize, 0, CellSize, CellSize));

    /// <summary>Before, an arrow, after. The hand that is asked for beats.</summary>
    private void DrawChange(HandPicture before, HandPicture after)
    {
        var beat = 1f + 0.10f * Mathf.Sin((float)(_time / BeatSeconds) * Mathf.Tau);
        DrawHand(At(0.36, 0.78), 210, before, PaintUi.OldPaper);
        DrawArrow(At(0.44, 0.78), At(0.52, 0.78), 13, PaintUi.Ink);
        DrawArrow(At(0.44, 0.78), At(0.52, 0.78), 0, PaintUi.Paper);
        DrawHand(At(0.64, 0.77), 340 * beat, after, PaintUi.Lime);
    }

    private void DrawHand(Vector2 centre, float size, HandPicture hand, Color paint)
    {
        if (_hasTracker)
        {
            HandPictures.Draw(this, centre, size, hand, paint);
        }
        else
        {
            HandPictures.DrawMouse(this, centre, size, hand, PaintUi.OldPaper, paint);
        }
    }

    /// <param name="from">Its beginning.</param>
    /// <param name="to">Its tip.</param>
    /// <param name="edge">Pixels it is bigger all round.</param>
    /// <param name="color">Of the paint.</param>
    private void DrawArrow(Vector2 from, Vector2 to, float edge, Color color)
    {
        var neck = to - new Vector2(56, 0);
        DrawLine(from - new Vector2(edge * 0.6f, 0), neck, color, 24 + edge, true);
        (_triangle[0], _triangle[1], _triangle[2]) = (neck + new Vector2(-edge * 0.6f, -46 - edge), to + new Vector2(edge * 1.1f, 0), neck + new Vector2(-edge * 0.6f, 46 + edge));
        DrawColoredPolygon(_triangle, color);
    }

    private void DrawSteps(TutorialGuide guide)
    {
        for (var step = 0; step < 3; step++)
        {
            var centre = At(0.5, 0.955) + new Vector2((step - 1) * 70, 0);
            DrawCircle(centre, 22, PaintUi.Ink);
            DrawCircle(centre, 16, step <= (int)guide.Picture ? PaintUi.Lime : PaintUi.OldPaper);
        }
    }
}
