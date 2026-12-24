using Godot;
using NeonSisters.Core;

namespace NeonSisters.UI;

/// <summary>The ring that fills while a fist is held in a menu: round the crosshair, or below the text of a screen without one.</summary>
public partial class HoldRing : Control
{
    private const float Radius = 74f;
    private const float Thickness = 16f;
    private const float InkEdge = 5f;
    private const float RestingHeight = 0.87f;

    private static readonly Color Lime = new("b7f03a");
    private static readonly Color Ink = new("14101a");

    private InputRouter? _router;
    private double _progress;

    /// <summary>False on screens without a crosshair.</summary>
    public bool FollowsAim { get; set; } = true;

    /// <summary>0 to 1.</summary>
    public double Progress
    {
        get => _progress;
        set
        {
            _progress = value;
            Visible = value > 0;
            QueueRedraw();
        }
    }

    public override void _Ready() => _router = GetNode<InputRouter>("/root/Router");

    public override void _Draw()
    {
        var centre = FollowsAim ? _router!.AimPoint - GlobalPosition : Size * new Vector2(0.5f, RestingHeight);
        var top = -Mathf.Pi / 2;
        DrawArc(centre, Radius, 0, Mathf.Tau, 64, Ink, Thickness + 2 * InkEdge, true);
        DrawArc(centre, Radius, top, top + Mathf.Tau * (float)Progress, 64, Lime, Thickness, true);
    }
}
