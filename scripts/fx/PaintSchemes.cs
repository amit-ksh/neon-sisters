using Godot;

namespace NeonSisters.Fx;

/// <summary>One scheme for each beat of the level (docs/ART_STYLE.md section 5).</summary>
public static class PaintSchemes
{
    public static readonly PaintScheme CanalRow = new(
        Key: new Color("ffb070"), KeyEnergy: 1.1f, KeyFrom: new Vector3(-7, 9, 5),
        Shade: new Color("1d3a48"), Rim: new Color("8fe3c7"), Fog: new Color("cdbf9a"), FogStart: 25,
        SkyTop: new Color("12202b"), SkyCloud: new Color("3b4a52"), Horizon: new Color("cdbf9a"), Warm: new Color("ff9a3c"));

    public static readonly PaintScheme FoundryYard = new(
        Key: new Color("ff8a4a"), KeyEnergy: 1.2f, KeyFrom: new Vector3(4, 5, -8),
        Shade: new Color("412c48"), Rim: new Color("ff9a3c"), Fog: new Color("6b4234"), FogStart: 20,
        SkyTop: new Color("2a1d2e"), SkyCloud: new Color("6b4234"), Horizon: new Color("ff9a3c"), Warm: new Color("ffe0a0"));

    public static readonly PaintScheme BellGate = new(
        Key: new Color("a8c8d8"), KeyEnergy: 1.0f, KeyFrom: new Vector3(7, 9, 4),
        Shade: new Color("1d3a48"), Rim: new Color("a8c8d8"), Fog: new Color("12202b"), FogStart: 30,
        SkyTop: new Color("12202b"), SkyCloud: new Color("3b4a52"), Horizon: new Color("6f8c99"), Warm: new Color("a8c8d8"));
}
