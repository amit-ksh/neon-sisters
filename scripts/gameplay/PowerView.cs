using Godot;
using NeonSisters.Fx;

namespace NeonSisters.Gameplay;

/// <summary>Jars of the Jar Party on their way.</summary>
public partial class PowerView : Node3D
{
    private const int JarCount = 12;
    private const float JarArchMetres = 2.2f;
    private const float TumblePerSecond = 540f;

    /// <summary>Where the sister throws from.</summary>
    private static readonly Vector3 Hand = new(-1.25f, 1.6f, -3.2f);

    private readonly FlyingJar[] _jars = new FlyingJar[JarCount];
    private BattleView? _battle;
    private int _nextJar;

    public override void _Ready()
    {
        for (var index = 0; index < JarCount; index++)
        {
            _jars[index] = new FlyingJar();
            AddChild(_jars[index]);
        }

        _battle = GetParent<BattleView>();
        _battle.EventRaised += OnBattleEvent;
        _battle.Emptied += OnEmptied;
    }

    public override void _ExitTree()
    {
        if (_battle != null)
        {
            _battle.EventRaised -= OnBattleEvent;
            _battle.Emptied -= OnEmptied;
        }
    }

    /// <summary>Everything moves with the fight and waits in a pause.</summary>
    public override void _Process(double delta)
    {
        var seconds = (float)_battle!.PictureSeconds;
        foreach (var jar in _jars)
        {
            jar.Step(seconds);
        }
    }

    private void OnEmptied()
    {
        foreach (var jar in _jars)
        {
            jar.Remove();
        }
    }

    private void OnBattleEvent(BattleEvent item)
    {
        if (item.Kind == BattleEventKind.JarThrown)
        {
            _jars[_nextJar].Fly(Hand, item.Position.ToGodot(), JarArchMetres, item.Value);
            _nextJar = (_nextJar + 1) % JarCount;
        }
    }

    /// <summary>A jar of plum jam with a cloth lid and a burning string.</summary>
    private static MeshSketch JarSketch() => new MeshSketch()
        .In("6a2c4e").At(0, 0, 0).Lathe(10, new(0.02f, -0.17f), new(0.14f, -0.16f), new(0.155f, -0.02f), new(0.11f, 0.1f))
        .In("e9dcb8").At(0, 0, 0).Lathe(10, new(0.15f, 0.09f), new(0.12f, 0.16f), new(0.01f, 0.18f))
        .In("ff9a3c").At(0, 0.24f, 0).Lathe(6, new(0.01f, -0.07f), new(0.045f, 0), new(0.005f, 0.09f));

    /// <summary>A jar on its way from the sister's hand to its target.</summary>
    private sealed partial class FlyingJar : MeshInstance3D
    {
        private static readonly ArrayMesh Shape = MeshKit.Build(JarSketch(), PaintMaterials.Figure(4));

        private Vector3 _from;
        private Vector3 _to;
        private float _archMetres;
        private float _seconds = 1f;
        private float _age = 1f;

        public FlyingJar()
        {
            Mesh = Shape;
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

        public void Remove()
        {
            _age = _seconds;
            Visible = false;
        }

        public void Step(float seconds)
        {
            var way = Mathf.Min(1f, _age / _seconds);
            _age += seconds;
            Visible = way < 1f;
            if (!Visible)
            {
                return;
            }

            RotationDegrees = new Vector3(-_age * TumblePerSecond, 25, 0);
            Position = _from.Lerp(_to, way) + Vector3.Up * (4f * _archMetres * way * (1f - way));
        }
    }
}
