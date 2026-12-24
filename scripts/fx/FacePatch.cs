using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>The curved patch in front of a head that carries the painted face, drawn from the front like a slide.</summary>
public static class FacePatch
{
    private const int Columns = 14;
    private const int Rows = 16;

    /// <summary>In front of the skin, so the two never fight for the same place.</summary>
    private const float Lift = 0.006f;

    public static ArrayMesh Build(SisterId id)
    {
        // The ellipsoid of the head in SisterSketches, and half the size of a drawing.
        var (middle, size, half) = id == SisterId.Tansy
            ? (new Vector3(0, 0.17f, 0), new Vector3(0.175f, 0.18f, 0.168f), new Vector2(0.178f, 0.178f))
            : (new Vector3(0, 0.17f, 0.004f), new Vector3(0.1485f, 0.18f, 0.155f), new Vector2(0.158f, 0.17f));
        var tool = new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        for (var row = 0; row <= Rows; row++)
        {
            for (var column = 0; column <= Columns; column++)
            {
                var uv = new Vector2(column / (float)Columns, row / (float)Rows);
                // A little lower than the middle: the forehead belongs to colander and scarf.
                var flat = new Vector2((uv.X * 2 - 1) * half.X, (1 - uv.Y * 2) * half.Y - 0.012f);
                var round = new Vector2(flat.X / size.X, flat.Y / size.Y);
                var depth = Mathf.Sqrt(Mathf.Max(0.02f, 1 - round.LengthSquared()));
                tool.SetUV(uv);
                tool.SetNormal(new Vector3(round.X / size.X, round.Y / size.Y, depth / size.Z).Normalized());
                tool.AddVertex(middle + new Vector3(flat.X, flat.Y, depth * size.Z + Lift));
            }
        }

        for (var row = 0; row < Rows; row++)
        {
            for (var column = 0; column < Columns; column++)
            {
                var first = row * (Columns + 1) + column;
                foreach (var corner in (int[])[first, first + 1, first + Columns + 2, first, first + Columns + 2, first + Columns + 1])
                {
                    tool.AddIndex(corner);
                }
            }
        }

        return tool.Commit();
    }
}
