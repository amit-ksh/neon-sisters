using System;
using System.Collections.Generic;
using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>One beat of the street while it is built: a sketch for each kind of paint, the lamps, and the place where work goes on.</summary>
public sealed class StreetSite(int seed)
{
    private const float Radian = MathF.PI / 180;

    private readonly Dictionary<StreetPiece, MeshSketch> _sketches = [];
    private readonly List<StreetLamp> _lamps = [];
    private readonly Random _random = new(seed);

    public IReadOnlyDictionary<StreetPiece, MeshSketch> Sketches => _sketches;
    public IReadOnlyList<StreetLamp> Lamps => _lamps;

    /// <summary>Everything is put relative to this.</summary>
    public Matrix4x4 Corner { get; private set; } = Matrix4x4.Identity;

    /// <summary>Moves the work to another corner of the beat, turned by degrees around y.</summary>
    public StreetSite MoveTo(float x, float y, float z, float turn = 0)
    {
        Corner = Matrix4x4.CreateRotationY(turn * Radian) * Matrix4x4.CreateTranslation(x, y, z);
        return this;
    }

    /// <summary>The next part goes to this place, turned by degrees around x, then y, then z.</summary>
    public MeshSketch Put(StreetPiece piece, string hex, float x, float y, float z, float turnX = 0, float turnY = 0, float turnZ = 0)
    {
        if (!_sketches.TryGetValue(piece, out var sketch))
        {
            sketch = new MeshSketch();
            _sketches.Add(piece, sketch);
        }

        sketch.At(x, y, z, turnX, turnY, turnZ).In(hex);
        sketch.Place *= Corner;
        return sketch;
    }

    public void Light(float x, float y, float z, string hex, float energy, float range, bool isSpare = false) =>
        _lamps.Add(new StreetLamp(Vector3.Transform(new Vector3(x, y, z), Corner), hex, energy, range, isSpare));

    public float Between(float least, float most) => float.Lerp(least, most, (float)_random.NextDouble());

    public string OneOf(params string[] choices) => choices[_random.Next(choices.Length)];

    public bool Chance(float share) => _random.NextDouble() < share;
}
