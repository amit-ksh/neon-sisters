using Godot;

namespace NeonSisters.Fx;

/// <summary>The last coat over the 3D picture (print_finish.gdshader): dabs, canvas, grading and coloured edges.</summary>
public partial class PrintFinish : ColorRect
{
    private static readonly StringName MeltsParameter = "melts";
    private static readonly StringName EdgeParameter = "edge_amount";
    private static readonly StringName TintParameter = "tint_amount";

    private static readonly StringName BeatParameter = "beat";

    private readonly ShaderMaterial _finish = PaintMaterials.Make("print_finish");
    private float _hurt;
    private float _slow;
    private int _beat;

    /// <summary>The Kuwahara filter, for the high tier.</summary>
    public bool Melts
    {
        set => _finish.SetShaderParameter(MeltsParameter, value);
    }

    /// <summary>Alarm red round the edge, 0 to 1.</summary>
    public float Hurt
    {
        get => _hurt;
        set => Set(ref _hurt, value, EdgeParameter);
    }

    /// <summary>Petrol over everything while time runs slowly, 0 to 1.</summary>
    public float Slow
    {
        get => _slow;
        set => Set(ref _slow, value, TintParameter);
    }

    /// <summary>The two flat drawings of <see cref="BigBeat"/>.</summary>
    public int Beat
    {
        set
        {
            if (_beat != value)
            {
                _beat = value;
                _finish.SetShaderParameter(BeatParameter, value);
            }
        }
    }

    public override void _Ready()
    {
        _finish.SetShaderParameter("canvas_grain", PaintMaterials.Picture("fx/canvas_grain.png"));
        Material = _finish;
        MouseFilter = MouseFilterEnum.Ignore;
        // Without the offsets it would keep its size of nothing.
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }

    private void Set(ref float field, float value, StringName parameter)
    {
        if (!Mathf.IsEqualApprox(field, value))
        {
            field = value;
            _finish.SetShaderParameter(parameter, value);
        }
    }
}
