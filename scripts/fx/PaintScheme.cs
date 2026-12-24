using Godot;

namespace NeonSisters.Fx;

/// <summary>The colours of one place (docs/ART_STYLE.md section 5), and how they blend into those of the next.</summary>
public readonly record struct PaintScheme(
    Color Key, float KeyEnergy, Vector3 KeyFrom, Color Shade, Color Rim, Color Fog, float FogStart,
    Color SkyTop, Color SkyCloud, Color Horizon, Color Warm)
{
    public PaintScheme Toward(PaintScheme other, float way) => new(
        Key.Lerp(other.Key, way), Mathf.Lerp(KeyEnergy, other.KeyEnergy, way), KeyFrom.Lerp(other.KeyFrom, way),
        Shade.Lerp(other.Shade, way), Rim.Lerp(other.Rim, way), Fog.Lerp(other.Fog, way), Mathf.Lerp(FogStart, other.FogStart, way),
        SkyTop.Lerp(other.SkyTop, way), SkyCloud.Lerp(other.SkyCloud, way), Horizon.Lerp(other.Horizon, way), Warm.Lerp(other.Warm, way));
}
