using Godot;
using NeonSisters.Fx;

namespace NeonSisters.UI;

/// <summary>A meter or a ring in one pull of the brush, wet as far as its amount (ui_paint.gdshader).</summary>
public partial class BrushMark : Control
{
    private static readonly StringName AmountParameter = "amount";
    private static readonly StringName WetParameter = "wet";
    private static readonly StringName RingParameter = "is_ring";

    private readonly ShaderMaterial _paint = PaintMaterials.Make("ui_paint");
    private Texture2D? _mark;
    private float _amount = -1;
    private Color _color = PaintUi.Lime;

    [Export] public bool IsRing { get; set; }

    [Export]
    public Color Color
    {
        get => _color;
        set
        {
            _color = value;
            _paint.SetShaderParameter(WetParameter, value);
        }
    }

    /// <summary>0 to 1.</summary>
    public float Amount
    {
        get => _amount;
        set
        {
            if (!Mathf.IsEqualApprox(_amount, value))
            {
                _amount = value;
                _paint.SetShaderParameter(AmountParameter, value);
            }
        }
    }

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _mark = PaintMaterials.Picture(IsRing ? "ui/ring.png" : "ui/swash.png");
        _paint.SetShaderParameter(RingParameter, IsRing);
        _paint.SetShaderParameter(WetParameter, _color);
        Material = _paint;
        Amount = Mathf.Max(0, _amount);
    }

    public override void _Draw() => DrawTextureRect(_mark, new Rect2(Vector2.Zero, Size), false);

    /// <summary>A ring round a point of its parent.</summary>
    public void Surround(Vector2 centre, float radius)
    {
        var size = Vector2.One * 2 * radius;
        if (Size != size)
        {
            Size = size;
            QueueRedraw();
        }

        Position = centre - size / 2;
    }
}
