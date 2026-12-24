using Godot;

namespace NeonSisters.Gameplay;

/// <summary>Simple pictures of both attacks until build step 12: a streak for each rivet, a growing ring for each swing.</summary>
public partial class AttackView : Node3D
{
    private const int StreakCount = 4;
    private const double StreakSeconds = 0.06;
    private const double RingSeconds = 0.22;
    private const float StreakWidth = 0.035f;

    /// <summary>Where the sister holds her weapon.</summary>
    private static readonly Vector3 Muzzle = new(-1.25f, 1.45f, -3.2f);
    private static readonly StandardMaterial3D Glow = new()
    {
        AlbedoColor = new Color("ffe0a0"),
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        NoDepthTest = true
    };

    private readonly MeshInstance3D[] _streaks = new MeshInstance3D[StreakCount];
    private readonly double[] _streakAges = new double[StreakCount];
    private readonly MeshInstance3D _ring = new();
    private BattleView? _battle;
    private double _ringAge = RingSeconds;
    private float _ringRadius;
    private int _nextStreak;

    public override void _Ready()
    {
        for (var index = 0; index < StreakCount; index++)
        {
            _streakAges[index] = StreakSeconds;
            _streaks[index] = new MeshInstance3D { Mesh = new BoxMesh(), MaterialOverride = Glow, Visible = false };
            AddChild(_streaks[index]);
        }

        _ring.Mesh = new TorusMesh { InnerRadius = 0.93f, OuterRadius = 1f };
        _ring.MaterialOverride = Glow;
        _ring.RotationDegrees = new Vector3(90, 0, 0);
        _ring.Visible = false;
        AddChild(_ring);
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

    public override void _Process(double delta)
    {
        for (var index = 0; index < StreakCount; index++)
        {
            _streakAges[index] += delta;
            _streaks[index].Visible = _streakAges[index] < StreakSeconds;
        }

        _ringAge += delta;
        _ring.Visible = _ringAge < RingSeconds;
        _ring.Scale = Vector3.One * (_ringRadius * Mathf.Lerp(0.4f, 1f, (float)(_ringAge / RingSeconds)));
    }

    private void OnBattleEvent(BattleEvent item)
    {
        switch (item.Kind)
        {
            case BattleEventKind.ShotFired or BattleEventKind.JarFired:
                ShowStreak(item.Position.ToGodot());
                break;
            case BattleEventKind.SwingLanded or BattleEventKind.GreatTollLanded:
                _ring.Position = item.Position.ToGodot();
                _ringRadius = item.Value;
                _ringAge = 0;
                break;
        }
    }

    private void ShowStreak(Vector3 end)
    {
        var way = end - Muzzle;
        _streaks[_nextStreak].Transform = new Transform3D(
            Basis.LookingAt(way) * Basis.FromScale(new Vector3(StreakWidth, StreakWidth, way.Length())),
            Muzzle + way / 2f);
        _streakAges[_nextStreak] = 0;
        _nextStreak = (_nextStreak + 1) % StreakCount;
    }
}
