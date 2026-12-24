using Godot;

namespace NeonSisters.Gameplay;

/// <summary>
/// Simple picture of the guard until build step 12: a mint ring in front of the sister that flashes on a hit. It is not
/// filled, because the enemies at the front line stand behind it, and an open palm is also how people rest.
/// </summary>
public partial class GuardView : MeshInstance3D
{
    private const float FlashPerSecond = 4f;
    private const float RestingAlpha = 0.6f;
    private const float FlashGrowth = 0.15f;

    private static readonly Color Mint = new("8fe3c7");
    private static readonly Color Cream = new("fff1cf");
    private static readonly Color Alarm = new("ff4f3e");

    private readonly StandardMaterial3D _ring = new()
    {
        ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        Transparency = BaseMaterial3D.TransparencyEnum.Alpha
    };

    private BattleView? _battle;
    private Color _flashColor = Cream;
    private float _flash;

    public override void _Ready()
    {
        Mesh = new TorusMesh { InnerRadius = 0.94f, OuterRadius = 1f, Rings = 40, RingSegments = 6 };
        MaterialOverride = _ring;
        Position = new Vector3(-1.2f, 1.2f, -3.4f);
        RotationDegrees = new Vector3(-90, 0, 0);
        Hide();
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
        var isRunning = _battle!.Battle is { Outcome: SessionOutcome.Running };
        var isUp = isRunning && _battle.Battle!.Guard.IsUp;
        _flash = isRunning ? Mathf.MoveToward(_flash, 0f, (float)delta * FlashPerSecond) : 0f;
        Visible = isUp || _flash > 0f;
        Scale = Vector3.One * (1f + FlashGrowth * _flash);
        _ring.AlbedoColor = Mint.Lerp(_flashColor, _flash) with { A = Mathf.Max(isUp ? RestingAlpha : 0f, _flash) };
    }

    private void OnBattleEvent(BattleEvent item)
    {
        switch (item.Kind)
        {
            case BattleEventKind.GuardPerfect:
                Flash(Cream);
                break;
            case BattleEventKind.GuardBlocked:
                Flash(Mint);
                break;
            case BattleEventKind.GuardBroken:
                Flash(Alarm);
                break;
        }
    }

    private void Flash(Color color)
    {
        _flashColor = color;
        _flash = 1f;
    }
}
