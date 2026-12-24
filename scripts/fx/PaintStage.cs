using Godot;

namespace NeonSisters.Fx;

/// <summary>Light, shade, fog and sky of the place, all from one <see cref="PaintScheme"/>, and the clock of drawn things.</summary>
public partial class PaintStage : Node3D
{
    /// <summary>Hand-drawn things move this often a second.</summary>
    public const double DrawingsPerSecond = 12;

    private const double SkyTurnSeconds = 2400;
    private const float FogDepth = 62;

    private static readonly StringName SkyTop = "top";
    private static readonly StringName SkyCloud = "cloud";
    private static readonly StringName SkyHorizon = "horizon";
    private static readonly StringName SkyWarm = "warm";
    private static readonly StringName ClockParameter = "paint_clock";
    private static readonly StringName DriftParameter = "paint_drift";
    private static readonly StringName ShadeParameter = "paint_shade";
    private static readonly StringName RimParameter = "paint_rim";

    private readonly ShaderMaterial _sky = PaintMaterials.Make("paint_sky");
    private readonly Environment _environment = new();
    private readonly DirectionalLight3D _key = new() { Name = "KeyLight", ShadowEnabled = true };
    private double _seconds;
    private long _drawing = -1;

    /// <summary>The low tier has no glow, and one plain shadow map for the near half of the street instead of two fine ones.</summary>
    public bool IsRich
    {
        set
        {
            _environment.GlowEnabled = value;
            _key.DirectionalShadowMode = value ? DirectionalLight3D.ShadowMode.Parallel2Splits : DirectionalLight3D.ShadowMode.Orthogonal;
            _key.DirectionalShadowMaxDistance = value ? 48 : 26;
            RenderingServer.DirectionalShadowAtlasSetSize(value ? 4096 : 2048, true);
        }
    }

    public override void _Ready()
    {
        _sky.SetShaderParameter("sky_picture", PaintMaterials.Picture("environment/sky_dusk.png"));
        _environment.BackgroundMode = Environment.BGMode.Sky;
        _environment.Sky = new Sky { SkyMaterial = _sky, RadianceSize = Sky.RadianceSizeEnum.Size32, ProcessMode = Sky.ProcessModeEnum.Quality };
        // The painted shader brings its own shade. This is for things that are not painted yet.
        _environment.AmbientLightSource = Environment.AmbientSource.Color;
        _environment.AmbientLightColor = new Color("a9b4bd");
        _environment.ReflectedLightSource = Environment.ReflectionSource.Disabled;
        _environment.FogEnabled = true;
        _environment.FogMode = Environment.FogModeEnum.Depth;
        _environment.FogSkyAffect = 0;
        _environment.FogLightEnergy = 1;
        _environment.GlowIntensity = 0.55f;
        _environment.GlowBloom = 0;
        _environment.GlowHdrThreshold = 1;
        _environment.GlowBlendMode = Environment.GlowBlendModeEnum.Additive;
        AddChild(new WorldEnvironment { Name = "WorldEnvironment", Environment = _environment });
        _key.ShadowBlur = 0.6f;
        AddChild(_key);
        IsRich = true;
        Apply(PaintSchemes.CanalRow);
    }

    public override void _Process(double delta)
    {
        _seconds += delta;
        var drawing = (long)(_seconds * DrawingsPerSecond);
        if (drawing == _drawing)
        {
            return;
        }

        _drawing = drawing;
        RenderingServer.GlobalShaderParameterSet(ClockParameter, (float)(drawing / DrawingsPerSecond % 3600));
        RenderingServer.GlobalShaderParameterSet(DriftParameter, (float)(_seconds / SkyTurnSeconds % 1));
    }

    public void Apply(PaintScheme scheme)
    {
        _key.LightColor = scheme.Key;
        _key.LightEnergy = scheme.KeyEnergy;
        _key.LookAtFromPosition(scheme.KeyFrom, Vector3.Zero);
        _environment.FogLightColor = scheme.Fog;
        _environment.FogDepthBegin = scheme.FogStart;
        _environment.FogDepthEnd = scheme.FogStart + FogDepth;
        _environment.FogDensity = 0.86f;
        RenderingServer.GlobalShaderParameterSet(ShadeParameter, scheme.Shade);
        RenderingServer.GlobalShaderParameterSet(RimParameter, scheme.Rim);
        _sky.SetShaderParameter(SkyTop, scheme.SkyTop);
        _sky.SetShaderParameter(SkyCloud, scheme.SkyCloud);
        _sky.SetShaderParameter(SkyHorizon, scheme.Horizon);
        _sky.SetShaderParameter(SkyWarm, scheme.Warm);
    }
}
