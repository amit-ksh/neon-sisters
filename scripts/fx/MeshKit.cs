using System.Linq;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>Makes Godot meshes of sketches. CUSTOM0 holds the smooth normals for the ink line.</summary>
public static class MeshKit
{
    private const Mesh.ArrayFormat Format =
        (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.RgbFloat << (int)Mesh.ArrayFormat.FormatCustom0Shift);

    public static ArrayMesh Build(MeshSketch sketch, Material? material = null)
    {
        var smooth = new float[sketch.Positions.Count * 3];
        var index = 0;
        foreach (var normal in sketch.SmoothNormals())
        {
            smooth[index++] = normal.X;
            smooth[index++] = normal.Y;
            smooth[index++] = normal.Z;
        }

        var arrays = new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex] = sketch.Positions.Select(place => place.ToGodot()).ToArray();
        arrays[(int)Mesh.ArrayType.Normal] = sketch.Normals.Select(normal => normal.ToGodot()).ToArray();
        // As on the screen: a mesh keeps 8 bits, and in linear light the dark colours would lose their hue. The shader converts.
        arrays[(int)Mesh.ArrayType.Color] = sketch.Colors.Select(color => new Color(color.X, color.Y, color.Z)).ToArray();
        arrays[(int)Mesh.ArrayType.Custom0] = smooth;
        arrays[(int)Mesh.ArrayType.Index] = sketch.Indices.ToArray();
        var mesh = new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arrays, null, null, Format);
        mesh.SurfaceSetMaterial(0, material);
        return mesh;
    }

    public static MeshInstance3D Instance(MeshSketch sketch, Material material, string name = "Part") =>
        new() { Name = name, Mesh = Build(sketch, material) };
}
