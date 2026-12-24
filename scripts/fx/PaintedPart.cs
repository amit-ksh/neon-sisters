using System;
using System.Collections.Generic;
using Godot;

namespace NeonSisters.Fx;

/// <summary>One moving part of a figure. Parts of the same shape share one mesh.</summary>
public partial class PaintedPart : MeshInstance3D
{
    private const float WobbleMetres = 0.006f;

    private static readonly StringName SeedParameter = "stroke_seed";
    private static readonly StringName FlashParameter = "hit_flash";
    private static readonly Dictionary<string, ArrayMesh> Shapes = [];

    private bool _isFlashing;

    /// <summary>Paints the whole part in paper white: hit confirmation.</summary>
    public bool IsFlashing
    {
        set
        {
            if (_isFlashing != value)
            {
                _isFlashing = value;
                SetInstanceShaderParameter(FlashParameter, value ? 1f : 0f);
            }
        }
    }

    /// <param name="shape">Name of the shape: the first part with this name builds the mesh.</param>
    /// <param name="sketch">Draws the shape.</param>
    /// <param name="material">What it is painted with.</param>
    /// <param name="seed">Parts with different seeds have their strokes at different places.</param>
    public static PaintedPart Of(string shape, Func<MeshSketch> sketch, Material material, float seed = 0)
    {
        if (!Shapes.TryGetValue(shape, out var mesh))
        {
            mesh = MeshKit.Build(sketch().Wobble(WobbleMetres));
            Shapes.Add(shape, mesh);
        }

        var part = new PaintedPart { Name = shape, Mesh = mesh, MaterialOverride = material };
        part.SetInstanceShaderParameter(SeedParameter, seed);
        return part;
    }

    /// <summary>Puts a part under a joint at a place.</summary>
    public PaintedPart On(Node3D joint, float x = 0, float y = 0, float z = 0)
    {
        Position = new Vector3(x, y, z);
        joint.AddChild(this);
        return this;
    }
}
