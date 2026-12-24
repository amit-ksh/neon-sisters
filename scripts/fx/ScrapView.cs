using System;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>Draws a <see cref="ScrapPile"/>: one batch for each shape.</summary>
public partial class ScrapView : Node3D
{
    private const int Stride = 16;

    private static readonly Aabb Everywhere = new(new Vector3(-60, -10, -120), new Vector3(120, 60, 130));

    private readonly MultiMesh[] _shapes = new MultiMesh[ScrapPile.Shapes];
    private readonly float[][] _numbers = new float[ScrapPile.Shapes][];
    private readonly int[] _counts = new int[ScrapPile.Shapes];

    public override void _Ready()
    {
        for (var shape = 0; shape < _shapes.Length; shape++)
        {
            _numbers[shape] = new float[ScrapPile.Capacity * Stride];
            _shapes[shape] = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                Mesh = MeshKit.Build(MachineSketches.Scrap(shape, "ffffff"), PaintMaterials.Figure(4)),
                InstanceCount = ScrapPile.Capacity,
                VisibleInstanceCount = 0
            };
            AddChild(new MultiMeshInstance3D
            {
                Name = $"Scrap{shape}",
                Multimesh = _shapes[shape],
                CustomAabb = Everywhere,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            });
        }
    }

    public void Show(ScrapPile pile)
    {
        Array.Clear(_counts);
        foreach (ref readonly var scrap in pile.Scraps)
        {
            if (scrap.IsVisible)
            {
                Add(scrap);
            }
        }

        for (var shape = 0; shape < _shapes.Length; shape++)
        {
            if (_counts[shape] > 0)
            {
                _shapes[shape].Buffer = _numbers[shape];
            }

            _shapes[shape].VisibleInstanceCount = _counts[shape];
        }
    }

    private void Add(in Scrap scrap)
    {
        var numbers = _numbers[scrap.Shape].AsSpan(_counts[scrap.Shape]++ * Stride, Stride);
        var basis = new Basis(scrap.Axis.ToGodot(), scrap.Angle).Scaled(Vector3.One * scrap.Scale);
        for (var row = 0; row < 3; row++)
        {
            numbers[row * 4] = basis.X[row];
            numbers[row * 4 + 1] = basis.Y[row];
            numbers[row * 4 + 2] = basis.Z[row];
            numbers[row * 4 + 3] = scrap.Place.ToGodot()[row];
        }

        var colour = new Color(scrap.Colour.X, scrap.Colour.Y, scrap.Colour.Z);
        for (var channel = 0; channel < 4; channel++)
        {
            numbers[12 + channel] = colour[channel];
        }
    }
}
