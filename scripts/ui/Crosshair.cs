using Godot;
using NeonSisters.Core;

namespace NeonSisters.UI;

/// <summary>Draws the aim reticle at Router.AimPoint. Cyan when aiming by hand, white with the mouse.</summary>
public partial class Crosshair : Control
{
    private const float PulseDecayPerSecond = 6f;

    private InputRouter? _router;
    private float _pulse;

    [Export] public float Radius { get; set; } = 28f;
    [Export] public float Thickness { get; set; } = 4f;
    [Export] public Color GestureColor { get; set; } = new(0.18f, 0.9f, 0.94f);
    [Export] public Color MouseColor { get; set; } = new(1f, 1f, 1f);
    [Export] public Color ShootColor { get; set; } = new(1f, 0.3f, 0.66f);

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
        QueueRedraw();
    }

    public override void _Draw()
    {
        if (_router == null)
        {
            return;
        }

        var centre = _router.AimPoint - GlobalPosition;
        var baseColor = _router.Source == InputSource.Gesture ? GestureColor : MouseColor;
        var color = baseColor.Lerp(ShootColor, _pulse);
        var radius = Radius * (1f + 0.35f * _pulse) * (_router.ShieldHeld ? 1.6f : 1f);
        DrawArc(centre, radius, 0f, Mathf.Tau, 48, color, Thickness, true);
        var gap = radius * 0.45f;
        var length = radius * 0.6f;
        DrawLine(centre + new Vector2(gap, 0), centre + new Vector2(gap + length, 0), color, Thickness, true);
        DrawLine(centre - new Vector2(gap, 0), centre - new Vector2(gap + length, 0), color, Thickness, true);
        DrawLine(centre + new Vector2(0, gap), centre + new Vector2(0, gap + length), color, Thickness, true);
        DrawLine(centre - new Vector2(0, gap), centre - new Vector2(0, gap + length), color, Thickness, true);
        DrawCircle(centre, Thickness * 0.75f, color);
    }
}
