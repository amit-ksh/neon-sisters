using Godot;
using NeonSisters.Fx;

namespace NeonSisters.Gameplay;

/// <summary>
/// The guard: a mint brush arc in front of the sister that swells when it takes a hit, cream when the guard was
/// perfect. It is open, because the enemies at the front line stand behind it, and an open palm is also how people rest.
/// </summary>
public partial class GuardView : Node3D
{
    private const float FlashPerSecond = 4f;
    private const float FlashGrowth = 0.08f;
    private const float Size = 1.35f;

    private static readonly System.Numerics.Vector3 Place = new(-1.25f, 1.05f, -3.5f);

    private BattleView? _battle;
    private EffectPaint _flashPaint = EffectPaint.Cream;
    private float _flash;
    private double _seconds;

    public override void _Ready()
    {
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

    public override void _Process(double delta)
    {
        var isRunning = _battle!.Battle is { Outcome: SessionOutcome.Running };
        var isUp = isRunning && _battle.Battle!.Guard.IsUp;
        _flash = isRunning ? Mathf.MoveToward(_flash, 0f, (float)_battle.PictureSeconds * FlashPerSecond) : 0f;
        _seconds += _battle.PictureSeconds;
        if (!isUp && _flash <= 0f)
        {
            return;
        }

        _battle.Effects.Hold(new Effect
        {
            Drawing = Drawing.Arc,
            // A broken guard stays red until it is gone: red and mint again would be two flashes.
            Paint = _flash > (isUp ? 0.4f : 0f) ? _flashPaint : EffectPaint.Mint,
            Place = Place,
            Size = Size * (1f + FlashGrowth * _flash),
            Age = _seconds
        });
    }

    private void OnEmptied() => _flash = 0;

    private void OnBattleEvent(BattleEvent item)
    {
        switch (item.Kind)
        {
            case BattleEventKind.GuardPerfect:
                Flash(EffectPaint.Cream);
                break;
            case BattleEventKind.GuardBlocked:
                Flash(EffectPaint.Mint);
                break;
            case BattleEventKind.GuardBroken:
                Flash(EffectPaint.Alarm);
                break;
        }
    }

    private void Flash(EffectPaint paint)
    {
        _flashPaint = paint;
        _flash = 1f;
    }
}
