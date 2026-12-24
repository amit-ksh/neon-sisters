using Godot;
using NeonSisters.Core;

namespace NeonSisters.UI;

/// <summary>The ring that fills while a fist is held in a menu: round the crosshair, or at a place of its own.</summary>
public partial class HoldRing : Control
{
    private const float Radius = 96f;

    private readonly BrushMark _ring = new() { Name = "Ring", IsRing = true };
    private InputRouter? _router;

    /// <summary>Share of the screen on screens where it does not follow the crosshair.</summary>
    public Vector2? Place { get; set; }

    /// <summary>0 to 1.</summary>
    public double Progress
    {
        set
        {
            Visible = value > 0;
            _ring.Amount = (float)value;
        }
    }

    public override void _Ready()
    {
        _router = GetNode<InputRouter>("/root/Router");
        AddChild(_ring);
    }

    public override void _Process(double delta)
    {
        if (Visible)
        {
            _ring.Surround(Place is { } place ? Size * place : _router!.AimPoint - GlobalPosition, Radius);
        }
    }
}
