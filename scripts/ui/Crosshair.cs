using Godot;
using NeonSisters.Core;

namespace NeonSisters.UI;

/// <summary>Draws the aim mark at Router.AimPoint: cream with an ink edge, so it reads on every background.</summary>
public partial class Crosshair : Control
{
    private const float PulseDecayPerSecond = 6f;
    private const float PulseGrowth = 0.35f;
    private const float GuardGrowth = 1.6f;
    private const float InkEdge = 4f;

    /// <summary>How fast the mark fades when the hand is lost, in shares per second.</summary>
    private const float FadePerSecond = 1.6f;

    private InputRouter? _router;
    private float _pulse;

    [Export] public float Radius { get; set; } = 34f;
    [Export] public float Thickness { get; set; } = 5f;
    [Export] public Color MarkColor { get; set; } = new("f3e6c8");
    [Export] public Color InkColor { get; set; } = new("14101a");

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _router = GetNodeOrNull<InputRouter>("/root/Router");
        Input.MouseMode = Input.MouseModeEnum.Hidden;
    }

    public override void _ExitTree() => Input.MouseMode = Input.MouseModeEnum.Visible;

    public override void _Process(double delta)
    {
        if (_router is { ShootPressed: true })
        {
            _pulse = 1f;
        }

        _pulse = Mathf.Max(0f, _pulse - (float)delta * PulseDecayPerSecond);
        var isLost = _router is { Source: InputSource.Gesture, PlayerPresent: false };
        Modulate = Modulate with { A = isLost ? Mathf.MoveToward(Modulate.A, 0f, (float)delta * FadePerSecond) : 1f };
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_router == null)
        {
            return;
        }

        var centre = _router.AimPoint - GlobalPosition;
        var radius = Radius * (1f + PulseGrowth * _pulse) * (_router.ShieldHeld ? GuardGrowth : 1f);
        DrawMark(centre, radius, InkEdge, InkColor);
        DrawMark(centre, radius, 0f, MarkColor);
    }

    private void DrawMark(Vector2 centre, float radius, float edge, Color color)
    {
        var width = Thickness + 2f * edge;
        DrawArc(centre, radius, 0f, Mathf.Tau, 48, color, width, true);
        var inner = radius * 0.55f - edge;
        var outer = radius * 1.35f + edge;
        DrawLine(centre + new Vector2(inner, 0), centre + new Vector2(outer, 0), color, width, true);
        DrawLine(centre - new Vector2(inner, 0), centre - new Vector2(outer, 0), color, width, true);
        DrawLine(centre + new Vector2(0, inner), centre + new Vector2(0, outer), color, width, true);
        DrawLine(centre - new Vector2(0, inner), centre - new Vector2(0, outer), color, width, true);
        DrawCircle(centre, Thickness * 0.8f + edge, color);
    }
}
