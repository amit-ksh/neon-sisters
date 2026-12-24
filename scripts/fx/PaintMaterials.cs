using System.Collections.Generic;
using Godot;

namespace NeonSisters.Fx;

/// <summary>The materials of the game, each made once. Colours come from the corners of the meshes.</summary>
public static class PaintMaterials
{
    /// <summary>The darkest colour of the game (docs/ART_STYLE.md section 4).</summary>
    public static readonly Color Ink = new("14101a");

    /// <summary>Share of their own colour that figures keep in the deepest shade.</summary>
    private const float OwnLight = 0.3f;

    private static readonly StringName Glow = "glow";
    private static readonly StringName GlowEnergy = "glow_energy";

    private static readonly Dictionary<(string Kind, float Line, float Size), ShaderMaterial> Painted = [];
    private static readonly Dictionary<float, ShaderMaterial> Lines = [];
    private static readonly Dictionary<(Color, float), ShaderMaterial> Glows = [];
    private static readonly Dictionary<(Color, Color, float, float, float, float), ShaderMaterial> Neons = [];

    /// <summary>Ground, walls and everything nobody shoots at. Broad strokes, a thin line or none.</summary>
    /// <param name="line">Width of the ink line in pixels, 0 for none.</param>
    /// <param name="strokeSize">Metres covered by the stroke picture.</param>
    public static ShaderMaterial World(float line = 0, float strokeSize = 7)
    {
        if (!Painted.TryGetValue(("world", line, strokeSize), out var material))
        {
            material = Make("painted");
            material.SetShaderParameter("strokes", Picture("fx/strokes_world.png"));
            material.SetShaderParameter("stroke_size", strokeSize);
            material.SetShaderParameter("grime", 0.45f);
            // Quieter than a figure, so that figures stand out.
            material.SetShaderParameter("tone_range", 0.2f);
            material.SetShaderParameter("hue_range", 0.16f);
            material.SetShaderParameter("relief", 0.12f);
            material.NextPass = line > 0 ? Line(line) : null;
            Painted.Add(("world", line, strokeSize), material);
        }

        return material;
    }

    /// <summary>Sisters and machines: small strokes, a strong line and a painted light along the edge.</summary>
    public static ShaderMaterial Figure(float line = 7f, float strokeSize = 1.5f)
    {
        if (!Painted.TryGetValue(("figure", line, strokeSize), out var material))
        {
            material = Make("painted");
            material.SetShaderParameter("strokes", Picture("fx/strokes_fine.png"));
            material.SetShaderParameter("stroke_size", strokeSize);
            material.SetShaderParameter("tone_range", 0.24f);
            material.SetShaderParameter("rim", 0.8f);
            material.SetShaderParameter("fill", OwnLight);
            material.NextPass = line > 0 ? Line(line) : null;
            Painted.Add(("figure", line, strokeSize), material);
        }

        return material;
    }

    /// <summary>A sculpted model: its own picture and colour, our strokes, light and line.</summary>
    public static ShaderMaterial Sculpted(Texture2D? picture, Color colour, float line = 5)
    {
        var material = Make("painted_model");
        material.SetShaderParameter("strokes", Picture("fx/strokes_fine.png"));
        if (picture != null)
        {
            material.SetShaderParameter("picture", picture);
        }

        material.SetShaderParameter("base", colour);
        material.SetShaderParameter("stroke_size", 1.5f);
        material.SetShaderParameter("tone_range", 0.24f);
        material.SetShaderParameter("rim", 0.8f);
        material.SetShaderParameter("fill", OwnLight);
        material.NextPass = Line(line);
        return material;
    }

    /// <summary>A painted thing that glows by itself, such as a hot furnace door.</summary>
    public static ShaderMaterial Glowing(Color glow, float energy)
    {
        if (!Glows.TryGetValue((glow, energy), out var material))
        {
            material = (ShaderMaterial)Figure().Duplicate();
            material.SetShaderParameter(Glow, glow);
            material.SetShaderParameter(GlowEnergy, energy);
            Glows.Add((glow, energy), material);
        }

        return material;
    }

    /// <summary>Tubes, lamps and hot liquid.</summary>
    public static ShaderMaterial Neon(Color core, Color body, float energy = 1.6f, float flow = 0, float flicker = 0, float line = 0)
    {
        if (!Neons.TryGetValue((core, body, energy, flow, flicker, line), out var material))
        {
            material = Make("neon");
            material.SetShaderParameter("strokes", Picture("fx/strokes_fine.png"));
            material.SetShaderParameter("core", core);
            material.SetShaderParameter("body", body);
            material.SetShaderParameter("energy", energy);
            material.SetShaderParameter("flow", flow);
            material.SetShaderParameter("flicker", flicker);
            material.NextPass = line > 0 ? Line(line) : null;
            Neons.Add((core, body, energy, flow, flicker, line), material);
        }

        return material;
    }

    public static ShaderMaterial Line(float width)
    {
        if (!Lines.TryGetValue(width, out var material))
        {
            material = Make("ink_outline");
            material.SetShaderParameter("width", width);
            material.SetShaderParameter("ink", Ink);
            Lines.Add(width, material);
        }

        return material;
    }

    public static ShaderMaterial Make(string shader) => new() { Shader = GD.Load<Shader>($"res://assets/shaders/{shader}.gdshader") };

    public static Texture2D Picture(string path) => GD.Load<Texture2D>($"res://assets/{path}");
}
