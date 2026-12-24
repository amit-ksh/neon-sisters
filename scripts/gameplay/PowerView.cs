using Godot;

namespace NeonSisters.Gameplay;

/// <summary>Simple pictures of jars, rockets and the Big Toll until build step 12: flying balls, growing bubbles and a ring on the ground.</summary>
public partial class PowerView : Node3D
{
    private const int BubbleCount = 24;
    private const int JarCount = 12;
    private const float JarArchMetres = 2.2f;

    /// <summary>Radius of a bubble per metre of distance, so that near ones do not cover the picture.</summary>
    private const float BubbleShare = 0.3f;
    private const float RocketShare = 0.045f;
    private const float TollMetres = 24f;
    private const float TollSeconds = 0.6f;

    /// <summary>Where the sister throws from.</summary>
    private static readonly Vector3 Hand = new(-1.25f, 1.6f, -3.2f);
    private static readonly Color Jam = new("e8452c");
    private static readonly Color Firework = new("ffd35c");
    private static readonly Color Bronze = new("c2913f");

    private readonly Bubble[] _bubbles = new Bubble[BubbleCount];
    private readonly FlyingJar[] _jars = new FlyingJar[JarCount];
    private BattleView? _battle;
    private readonly MeshInstance3D _toll = new();
    private float _tollAge = TollSeconds;
    private int _nextBubble;
    private int _nextJar;

    public override void _Ready()
    {
        var ball = new SphereMesh { Radius = 1f, Height = 2f, RadialSegments = 20, Rings = 10 };
        for (var index = 0; index < BubbleCount; index++)
        {
            _bubbles[index] = new Bubble { Mesh = ball };
            AddChild(_bubbles[index]);
        }

        for (var index = 0; index < JarCount; index++)
        {
            _jars[index] = new FlyingJar { Mesh = ball };
            AddChild(_jars[index]);
        }

        _toll.Mesh = new TorusMesh { InnerRadius = 0.94f, OuterRadius = 1f, Rings = 48, RingSegments = 6 };
        _toll.MaterialOverride = new StandardMaterial3D { AlbedoColor = Bronze, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
        _toll.Position = new Vector3(0f, 0.15f, -3f);
        _toll.Hide();
        AddChild(_toll);
        _battle = GetParent<BattleView>();
        _battle.EventRaised += OnBattleEvent;
    }

    public override void _ExitTree()
    {
        if (_battle != null)
        {
            _battle.EventRaised -= OnBattleEvent;
        }
    }

    /// <summary>Everything moves with the fight: it waits in a pause and is gone when there is none.</summary>
    public override void _Process(double delta)
    {
        var isThere = _battle!.Battle != null;
        var seconds = _battle.IsPaused ? 0f : (float)delta;
        foreach (var bubble in _bubbles)
        {
            bubble.Step(isThere ? seconds : float.MaxValue);
        }

        foreach (var jar in _jars)
        {
            jar.Step(isThere ? seconds : float.MaxValue);
        }

        _tollAge = isThere ? _tollAge + seconds : TollSeconds;
        _toll.Visible = _tollAge < TollSeconds;
        var radius = TollMetres * Mathf.Min(1f, _tollAge / TollSeconds);
        _toll.Scale = new Vector3(radius, 1f, radius);
    }

    private void OnBattleEvent(BattleEvent item)
    {
        var place = item.Position.ToGodot();
        switch (item.Kind)
        {
            case BattleEventKind.JarThrown:
                _jars[_nextJar].Fly(Hand, place, JarArchMetres, item.Value);
                _nextJar = (_nextJar + 1) % JarCount;
                break;
            case BattleEventKind.JarBurst:
                Blow(place, Mathf.Max(1.2f, item.Value), Jam, 0.3f);
                break;
            case BattleEventKind.RocketBurst:
                Blow(place, Mathf.Clamp(place.Length() * RocketShare, 0.3f, 1.1f), Firework, 0.35f);
                break;
            case BattleEventKind.GreatTollLanded:
                Blow(place, item.Value, Bronze, 0.35f);
                break;
            case BattleEventKind.PowerStarted when (PowerKind)item.Value == PowerKind.Special && _battle!.Battle?.Sister.Id == SisterId.Oda:
                _tollAge = 0f;
                break;
        }
    }

    private void Blow(Vector3 place, float radius, Color color, float seconds)
    {
        _bubbles[_nextBubble].Blow(place, Mathf.Min(radius, place.Length() * BubbleShare), color, seconds);
        _nextBubble = (_nextBubble + 1) % BubbleCount;
    }

    /// <summary>A ball of colour that grows and fades.</summary>
    private sealed partial class Bubble : MeshInstance3D
    {
        private readonly StandardMaterial3D _color = new()
        {
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            CullMode = BaseMaterial3D.CullModeEnum.Disabled
        };

        private float _radius;
        private float _seconds = 1f;
        private float _age = 1f;

        public Bubble()
        {
            MaterialOverride = _color;
            Visible = false;
        }

        public void Blow(Vector3 place, float radius, Color color, float seconds)
        {
            Position = place;
            _color.AlbedoColor = color;
            _radius = radius;
            _seconds = seconds;
            _age = 0f;
        }

        public void Step(float seconds)
        {
            var way = Mathf.Min(1f, _age / _seconds);
            _age += seconds;
            Visible = way < 1f;
            Scale = Vector3.One * (_radius * Mathf.Lerp(0.3f, 1f, Mathf.Sqrt(way)));
            _color.AlbedoColor = _color.AlbedoColor with { A = 0.6f * (1f - way) };
        }
    }

    /// <summary>A jar on its way from the sister's hand to its target.</summary>
    private sealed partial class FlyingJar : MeshInstance3D
    {
        private Vector3 _from;
        private Vector3 _to;
        private float _archMetres;
        private float _seconds = 1f;
        private float _age = 1f;

        public FlyingJar()
        {
            MaterialOverride = new StandardMaterial3D { AlbedoColor = Jam, Roughness = 0.4f };
            Scale = Vector3.One * 0.16f;
            Visible = false;
        }

        public void Fly(Vector3 from, Vector3 to, float archMetres, float seconds)
        {
            _from = from;
            _to = to;
            _archMetres = archMetres;
            _seconds = seconds;
            _age = 0f;
        }

        public void Step(float seconds)
        {
            var way = Mathf.Min(1f, _age / _seconds);
            _age += seconds;
            Visible = way < 1f;
            Position = _from.Lerp(_to, way) + Vector3.Up * (4f * _archMetres * way * (1f - way));
        }
    }
}
