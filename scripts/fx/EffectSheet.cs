using System;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>Draws all effects of an <see cref="EffectPool"/> in two draw calls: one between the things, one on top.</summary>
public partial class EffectSheet : Node3D
{
    private const int Most = EffectPool.Capacity + EffectPool.HeldCapacity;

    private static readonly Aabb Everywhere = new(new Vector3(-60, -10, -120), new Vector3(120, 60, 130));

    private readonly Layer _between = new("fx_flipbook", 0);
    private readonly Layer _onTop = new("fx_flipbook_top", 1);
    private Vector3 _right;
    private Vector3 _up;
    private Vector3 _toViewer;

    public override void _Ready()
    {
        AddChild(_between.View);
        AddChild(_onTop.View);
    }

    /// <param name="pool">What to draw.</param>
    /// <param name="viewer">Directions of the camera in battle coordinates.</param>
    public void Show(EffectPool pool, Basis viewer)
    {
        _right = viewer.X;
        _up = viewer.Y;
        _toViewer = viewer.Z;
        foreach (ref readonly var effect in pool.Running)
        {
            if (effect.IsVisible)
            {
                Draw(effect);
            }
        }

        foreach (ref readonly var effect in pool.Held)
        {
            Draw(effect);
        }

        _between.Finish();
        _onTop.Finish();
    }

    private void Draw(in Effect effect)
    {
        var place = effect.Place.ToGodot();
        var right = _right;
        var up = _up;
        if (effect.IsFlat)
        {
            right = Vector3.Right;
            up = Vector3.Forward;
        }

        right *= effect.Size;
        up *= effect.Size;
        var along = effect.Along.ToGodot();
        if (along != Vector3.Zero)
        {
            right = along;
            up = _toViewer.Cross(along).Normalized() * effect.Size;
        }
        else if (effect.Roll != 0)
        {
            var (sine, cosine) = Mathf.SinCos(effect.Roll);
            (right, up) = (right * cosine + up * sine, up * cosine - right * sine);
        }

        (effect.IsOnTop ? _onTop : _between).Add(place, right, up, effect);
    }

    /// <summary>One batch of quads.</summary>
    private sealed class Layer
    {
        private const int Stride = 20;

        private readonly float[] _numbers = new float[Most * Stride];
        private readonly MultiMesh _quads;
        private int _count;

        public Layer(string shader, int priority)
        {
            var material = PaintMaterials.Make(shader);
            material.SetShaderParameter("sheet", PaintMaterials.Picture("fx/fx_atlas.png"));
            material.SetShaderParameter("ink", PaintMaterials.Ink);
            material.RenderPriority = priority + 1;
            _quads = new MultiMesh
            {
                TransformFormat = MultiMesh.TransformFormatEnum.Transform3D,
                UseColors = true,
                UseCustomData = true,
                Mesh = new QuadMesh { Size = new Vector2(2, 2), Material = material },
                InstanceCount = Most,
                VisibleInstanceCount = 0
            };
            View = new MultiMeshInstance3D
            {
                Name = shader,
                Multimesh = _quads,
                CustomAabb = Everywhere,
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off
            };
        }

        public MultiMeshInstance3D View { get; }

        public void Add(Vector3 place, Vector3 right, Vector3 up, in Effect effect)
        {
            if (_count == Most)
            {
                return;
            }

            var numbers = _numbers.AsSpan(_count++ * Stride, Stride);
            for (var row = 0; row < 3; row++)
            {
                numbers[row * 4] = right[row];
                numbers[row * 4 + 1] = up[row];
                numbers[row * 4 + 2] = row == 2 ? 1 : 0;
                numbers[row * 4 + 3] = place[row];
            }

            effect.Paint.Body.CopyTo(numbers[12..]);
            numbers[15] = effect.Cell;
            effect.Paint.Core.CopyTo(numbers[16..]);
            numbers[19] = 1;
        }

        public void Finish()
        {
            if (_count > 0)
            {
                _quads.Buffer = _numbers;
            }

            _quads.VisibleInstanceCount = _count;
            _count = 0;
        }
    }
}
