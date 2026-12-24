using System;
using System.Collections.Generic;
using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>
/// Builds the triangles of a thing from a few simple shapes: turned on a lathe, bent from a tube, sawn from a block or
/// cut from ribbon. Knows nothing of Godot, <c>MeshKit</c> makes a mesh of it. Every part has its own colour, so
/// a whole figure can be one mesh with one material.
/// </summary>
public sealed class MeshSketch
{
    /// <summary>Two faces that meet at a sharper angle than this get a hard edge.</summary>
    private const float SharpEdge = 0.72f;

    /// <summary>Corners closer than this are one corner.</summary>
    private const float SamePlace = 0.0005f;

    private readonly List<Vector3> _positions = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Vector3> _colors = [];
    private readonly List<int> _indices = [];
    private Vector3 _stretch = Vector3.One;

    public IReadOnlyList<Vector3> Positions => _positions;
    public IReadOnlyList<Vector3> Normals => _normals;

    /// <summary>Red, green and blue from 0 to 1.</summary>
    public IReadOnlyList<Vector3> Colors => _colors;

    /// <summary>Three per triangle, clockwise when seen from outside, as Godot wants it.</summary>
    public IReadOnlyList<int> Indices => _indices;

    /// <summary>Where the next parts go.</summary>
    public Matrix4x4 Place { get; set; } = Matrix4x4.Identity;

    /// <summary>Colour of the next parts.</summary>
    public Vector3 Paint { get; set; } = Vector3.One;

    /// <summary>Puts the next parts at a place, turned by degrees around x, then y, then z.</summary>
    public MeshSketch At(float x, float y, float z, float turnX = 0, float turnY = 0, float turnZ = 0)
    {
        const float radians = MathF.PI / 180;
        Place = Matrix4x4.CreateRotationX(turnX * radians) * Matrix4x4.CreateRotationY(turnY * radians)
            * Matrix4x4.CreateRotationZ(turnZ * radians) * Matrix4x4.CreateTranslation(x, y, z);
        _stretch = Vector3.One;
        return this;
    }

    /// <summary>Makes the next parts broader, higher or deeper, until the next <see cref="At"/>.</summary>
    public MeshSketch Stretch(float x, float y, float z)
    {
        _stretch = new Vector3(x, y, z);
        return this;
    }

    /// <summary>Gives the next parts a colour, like "ff4f3e".</summary>
    public MeshSketch In(string hex)
    {
        var value = Convert.ToInt32(hex, 16);
        Paint = new Vector3(value >> 16, (value >> 8) & 255, value & 255) / 255f;
        return this;
    }

    /// <summary>
    /// Turns a profile round the y axis. Each point is a radius and a height. Outside is on the right of the way from the
    /// first to the last point: up the outside of a cup, over the rim and down the inside. The ends are closed.
    /// </summary>
    public MeshSketch Lathe(int sides, params Vector2[] profile)
    {
        // Along the profile, a corner that is not sharp shares one normal.
        for (var part = 0; part + 1 < profile.Length; part++)
        {
            var from = profile[part];
            var to = profile[part + 1];
            var own = Across(from, to);
            var first = part > 0 ? Blend(own, Across(profile[part - 1], from)) : own;
            var second = part + 2 < profile.Length ? Blend(own, Across(to, profile[part + 2])) : own;
            Band(sides, from, to, first, second);
        }

        Lid(sides, profile[0], -1);
        Lid(sides, profile[^1], 1);
        return this;
    }

    /// <summary>A round body with soft ends: a pebble, a bulb, a head.</summary>
    public MeshSketch Ball(float radius, float height, int sides = 12, int rings = 7)
    {
        var profile = new Vector2[rings + 1];
        for (var ring = 0; ring <= rings; ring++)
        {
            var angle = MathF.PI * ring / rings;
            profile[ring] = new Vector2(ring == 0 || ring == rings ? 0 : MathF.Sin(angle) * radius, -MathF.Cos(angle) * height / 2);
        }

        return Lathe(sides, profile);
    }

    /// <summary>A tube through points, with a radius at each: a limb, a pipe, a hook. The ends are closed.</summary>
    public MeshSketch Tube(int sides, params Vector4[] path)
    {
        path = WithoutRepeats(path);
        var way = Vector3.Normalize(PointOf(path[1]) - PointOf(path[0]));
        var side = Vector3.Normalize(Vector3.Cross(way, MathF.Abs(way.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
        var before = new Vector3[sides];
        var beforeOut = new Vector3[sides];
        for (var knot = 0; knot < path.Length; knot++)
        {
            var here = PointOf(path[knot]);
            var next = knot + 1 < path.Length ? Vector3.Normalize(PointOf(path[knot + 1]) - here) : way;
            var last = knot > 0 ? Vector3.Normalize(here - PointOf(path[knot - 1])) : next;
            var middle = Between(last, next);
            // Carry the side along the bend, so the tube does not twist.
            side = Vector3.Normalize(side - middle * Vector3.Dot(side, middle));
            var up = Vector3.Cross(side, middle);
            var ring = new Vector3[sides];
            var ringOut = new Vector3[sides];
            for (var spoke = 0; spoke < sides; spoke++)
            {
                var (sine, cosine) = MathF.SinCos(MathF.Tau * spoke / sides);
                ringOut[spoke] = side * cosine + up * sine;
                ring[spoke] = here + ringOut[spoke] * path[knot].W;
            }

            if (knot > 0)
            {
                for (var spoke = 0; spoke < sides; spoke++)
                {
                    var beside = (spoke + 1) % sides;
                    Quad(before[spoke], before[beside], ring[beside], ring[spoke], beforeOut[spoke], beforeOut[beside], ringOut[beside], ringOut[spoke]);
                }
            }

            if (knot == 0 || knot == path.Length - 1)
            {
                Fan(here, ring, knot == 0 ? -middle : middle);
            }

            (before, beforeOut, way) = (ring, ringOut, next);
        }

        return this;
    }

    /// <summary>A block with sawn-off edges.</summary>
    public MeshSketch Box(float width, float height, float depth, float bevel = 0.02f)
    {
        var half = new Vector3(width, height, depth) / 2;
        bevel = MathF.Min(bevel, MathF.Min(half.X, MathF.Min(half.Y, half.Z)) * 0.9f);
        var flat = half - new Vector3(bevel);
        Span<float> signs = [-1, 1];
        foreach (var x in signs)
        {
            Face(new Vector3(x, 0, 0), Vector3.UnitY, Vector3.UnitZ);
            Face(new Vector3(0, x, 0), Vector3.UnitZ, Vector3.UnitX);
            Face(new Vector3(0, 0, x), Vector3.UnitX, Vector3.UnitY);
            foreach (var y in signs)
            {
                Edge(new Vector3(x, 0, 0), new Vector3(0, y, 0), Vector3.UnitZ);
                Edge(new Vector3(x, 0, 0), new Vector3(0, 0, y), Vector3.UnitY);
                Edge(new Vector3(0, x, 0), new Vector3(0, 0, y), Vector3.UnitX);
                foreach (var z in signs)
                {
                    Triangle(
                        new Vector3(x * half.X, y * flat.Y, z * flat.Z), new Vector3(x * flat.X, y * half.Y, z * flat.Z),
                        new Vector3(x * flat.X, y * flat.Y, z * half.Z), x * Vector3.UnitX, y * Vector3.UnitY, z * Vector3.UnitZ);
                }
            }
        }

        return this;

        void Face(Vector3 outside, Vector3 one, Vector3 two)
        {
            var middle = outside * half;
            one *= flat;
            two *= flat;
            Quad(middle - one - two, middle + one - two, middle + one + two, middle - one + two, outside, outside, outside, outside);
        }

        void Edge(Vector3 first, Vector3 second, Vector3 along)
        {
            var end = along * flat;
            var one = first * half + second * flat;
            var two = first * flat + second * half;
            Quad(one - end, one + end, two + end, two - end, first, first, second, second);
        }
    }

    /// <summary>A flat band through points, seen from both sides: a strap, a scarf, a pennant. W is the breadth.</summary>
    /// <param name="across">Which way the band is broad. Never along the band itself.</param>
    /// <param name="path">Points and breadths.</param>
    public MeshSketch Ribbon(Vector3 across, params Vector4[] path)
    {
        const float thickness = 0.008f;
        path = WithoutRepeats(path);
        across = Vector3.Normalize(across);
        // Four corners at each point: left and right above, left and right below.
        var before = new Vector3[4];
        for (var knot = 0; knot < path.Length; knot++)
        {
            var here = PointOf(path[knot]);
            var next = knot + 1 < path.Length ? Vector3.Normalize(PointOf(path[knot + 1]) - here) : Vector3.Zero;
            var last = knot > 0 ? Vector3.Normalize(here - PointOf(path[knot - 1])) : next;
            var way = knot + 1 < path.Length ? Between(last, next) : last;
            var outside = Vector3.Cross(across, way);
            if (outside.LengthSquared() < 1e-4f)
            {
                throw new ArgumentException("A band cannot be broad along its own way.", nameof(across));
            }

            outside = Vector3.Normalize(outside);
            var lift = outside * thickness / 2;
            var side = across * path[knot].W / 2;
            Vector3[] ring = [here - side + lift, here + side + lift, here - side - lift, here + side - lift];
            if (knot > 0)
            {
                Quad(before[0], before[1], ring[1], ring[0], outside, outside, outside, outside);
                Quad(before[2], before[3], ring[3], ring[2], -outside, -outside, -outside, -outside);
                Quad(before[0], before[2], ring[2], ring[0], -across, -across, -across, -across);
                Quad(before[1], before[3], ring[3], ring[1], across, across, across, across);
            }

            if (knot == 0 || knot == path.Length - 1)
            {
                var end = knot == 0 ? -way : way;
                Quad(ring[0], ring[1], ring[3], ring[2], end, end, end, end);
            }

            before = ring;
        }

        return this;
    }

    /// <summary>
    /// Pushes every corner a little out of true, so nothing looks made by a machine. Corners at the same place move
    /// together and nothing tears.
    /// </summary>
    public MeshSketch Wobble(float amount, int seed = 1)
    {
        for (var index = 0; index < _positions.Count; index++)
        {
            var key = KeyOf(_positions[index]);
            var hash = (uint)HashCode(key.X, key.Y, key.Z, seed);
            var push = new Vector3((hash & 1023) / 1023f, ((hash >> 10) & 1023) / 1023f, ((hash >> 20) & 1023) / 1023f) * 2 - Vector3.One;
            _positions[index] += push * amount;
        }

        return this;
    }

    /// <summary>
    /// For every corner the mean direction of all faces that meet at its place. The ink line grows along these, so it
    /// stays closed at hard edges.
    /// </summary>
    public Vector3[] SmoothNormals()
    {
        var sums = new Dictionary<(int, int, int), Vector3>();
        for (var index = 0; index < _indices.Count; index += 3)
        {
            var (a, b, c) = (_indices[index], _indices[index + 1], _indices[index + 2]);
            for (var corner = 0; corner < 3; corner++)
            {
                // Weighed by its angle at the corner: how a face is cut into triangles must not matter.
                var toB = Vector3.Normalize(_positions[b] - _positions[a]);
                var toC = Vector3.Normalize(_positions[c] - _positions[a]);
                var outside = Vector3.Cross(toC, toB);
                if (outside.LengthSquared() > 1e-12f)
                {
                    var key = KeyOf(_positions[a]);
                    var angle = MathF.Acos(Math.Clamp(Vector3.Dot(toB, toC), -1, 1));
                    sums[key] = sums.GetValueOrDefault(key) + Vector3.Normalize(outside) * angle;
                }

                (a, b, c) = (b, c, a);
            }
        }

        var smooth = new Vector3[_positions.Count];
        for (var index = 0; index < smooth.Length; index++)
        {
            var sum = sums.GetValueOrDefault(KeyOf(_positions[index]));
            smooth[index] = sum.LengthSquared() > 1e-6f ? Vector3.Normalize(sum) : _normals[index];
        }

        return smooth;
    }

    /// <summary>The direction in the middle of a bend. Where a path turns straight back, there is none: the new way counts.</summary>
    private static Vector3 Between(Vector3 last, Vector3 next)
    {
        var sum = last + next;
        return sum.LengthSquared() > 1e-6f ? Vector3.Normalize(sum) : next;
    }

    private static Vector4[] WithoutRepeats(Vector4[] path)
    {
        var points = new List<Vector4>(path.Length);
        foreach (var point in path)
        {
            if (points.Count == 0 || Vector3.Distance(PointOf(points[^1]), PointOf(point)) > SamePlace)
            {
                points.Add(point);
            }
        }

        return points.Count > 1 ? points.ToArray() : throw new ArgumentException("A path needs two different points.", nameof(path));
    }

    private static Vector3 PointOf(Vector4 knot) => new(knot.X, knot.Y, knot.Z);

    private static (int X, int Y, int Z) KeyOf(Vector3 place) =>
        ((int)MathF.Round(place.X / SamePlace), (int)MathF.Round(place.Y / SamePlace), (int)MathF.Round(place.Z / SamePlace));

    // The one of .NET is different in every run.
    private static int HashCode(int x, int y, int z, int seed)
    {
        unchecked
        {
            var hash = (uint)(x * 73856093 ^ y * 19349663 ^ z * 83492791 ^ seed * 1540483477);
            hash = (hash ^ (hash >> 15)) * 0x85ebca6b;
            hash = (hash ^ (hash >> 13)) * 0xc2b2ae35;
            return (int)(hash ^ (hash >> 16));
        }
    }

    /// <summary>The direction out of a profile that is drawn from bottom to top.</summary>
    private static Vector2 Across(Vector2 from, Vector2 to)
    {
        var along = to - from;
        return along.LengthSquared() > 1e-12f ? Vector2.Normalize(new Vector2(along.Y, -along.X)) : Vector2.UnitX;
    }

    private static Vector2 Blend(Vector2 own, Vector2 other) => Vector2.Dot(own, other) > SharpEdge ? Vector2.Normalize(own + other) : own;

    private void Band(int sides, Vector2 from, Vector2 to, Vector2 fromOut, Vector2 toOut)
    {
        for (var side = 0; side < sides; side++)
        {
            var one = MathF.SinCos(MathF.Tau * side / sides);
            var two = MathF.SinCos(MathF.Tau * ((side + 1) % sides) / sides);
            Quad(Turn(from, one), Turn(from, two), Turn(to, two), Turn(to, one), Turn(fromOut, one), Turn(fromOut, two), Turn(toOut, two), Turn(toOut, one));
        }
    }

    private static Vector3 Turn(Vector2 point, (float Sin, float Cos) way) => new(point.X * way.Cos, point.Y, point.X * way.Sin);

    private void Lid(int sides, Vector2 end, float up)
    {
        if (end.X <= SamePlace)
        {
            return;
        }

        var ring = new Vector3[sides];
        for (var side = 0; side < sides; side++)
        {
            ring[side] = Turn(end, MathF.SinCos(MathF.Tau * side / sides));
        }

        Fan(new Vector3(0, end.Y, 0), ring, new Vector3(0, up, 0));
    }

    private void Fan(Vector3 middle, Vector3[] ring, Vector3 outside)
    {
        for (var side = 0; side < ring.Length; side++)
        {
            Triangle(middle, ring[side], ring[(side + 1) % ring.Length], outside, outside, outside);
        }
    }

    private void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 aOut, Vector3 bOut, Vector3 cOut, Vector3 dOut)
    {
        var first = _positions.Count;
        Corner(a, aOut);
        Corner(b, bOut);
        Corner(c, cOut);
        Corner(d, dOut);
        Join(first, first + 1, first + 2);
        Join(first, first + 2, first + 3);
    }

    private void Triangle(Vector3 a, Vector3 b, Vector3 c, Vector3 aOut, Vector3 bOut, Vector3 cOut)
    {
        var first = _positions.Count;
        Corner(a, aOut);
        Corner(b, bOut);
        Corner(c, cOut);
        Join(first, first + 1, first + 2);
    }

    private void Corner(Vector3 place, Vector3 outside)
    {
        _positions.Add(Vector3.Transform(place * _stretch, Place));
        var turned = Vector3.TransformNormal(outside / _stretch, Place);
        _normals.Add(turned.LengthSquared() > 1e-12f ? Vector3.Normalize(turned) : Vector3.UnitY);
        _colors.Add(Paint);
    }

    private void Join(int a, int b, int c)
    {
        var face = Vector3.Cross(_positions[b] - _positions[a], _positions[c] - _positions[a]);
        if (face.LengthSquared() < 1e-16f)
        {
            // Two corners at one place, at the tip of a lathe.
            return;
        }

        var isClockwise = Vector3.Dot(face, _normals[a] + _normals[b] + _normals[c]) < 0;
        _indices.Add(a);
        _indices.Add(isClockwise ? b : c);
        _indices.Add(isClockwise ? c : b);
    }
}
