using Godot;
using NeonSisters.Fx;

namespace NeonSisters.Gameplay;

/// <summary>Rivets on their way: a brush streak from the kettle to the target, whose tail follows its head.</summary>
public partial class AttackView : Node3D
{
    private const int StreakCount = 4;
    private const double StreakSeconds = 0.09;

    /// <summary>Half of the width, as a share of the distance to its middle.</summary>
    private const float WidthShare = 0.013f;

    private readonly Streak[] _streaks = new Streak[StreakCount];
    private BattleView? _battle;
    private SisterView? _sister;
    private int _nextStreak;

    public override void _Ready()
    {
        OnEmptied();
        _battle = GetParent<BattleView>();
        _sister = GetNode<SisterView>("%SisterView");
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
        if (_battle!.Battle == null)
        {
            return;
        }

        for (var index = 0; index < StreakCount; index++)
        {
            var streak = _streaks[index];
            if (streak.Age >= StreakSeconds)
            {
                continue;
            }

            var tail = streak.From.Lerp(streak.To, (float)(streak.Age / StreakSeconds));
            var middle = ((tail + streak.To) / 2).ToNumerics();
            _battle.Effects.Hold(new Effect
            {
                Drawing = Drawing.Streak,
                Paint = EffectPaint.Rivet,
                Place = middle,
                Along = ((streak.To - tail) / 2).ToNumerics(),
                Size = WidthShare * System.Numerics.Vector3.Distance(middle, _battle.Effects.Eye),
                Age = streak.Age
            });
            _streaks[index] = streak with { Age = streak.Age + _battle.PictureSeconds };
        }
    }

    private void OnEmptied() => System.Array.Fill(_streaks, new Streak(default, default, StreakSeconds));

    private void OnBattleEvent(BattleEvent item)
    {
        if (item.Kind is BattleEventKind.ShotFired or BattleEventKind.JarFired)
        {
            _streaks[_nextStreak] = new Streak(_sister!.Muzzle, item.Position.ToGodot(), 0);
            _nextStreak = (_nextStreak + 1) % StreakCount;
        }
    }

    private readonly record struct Streak(Vector3 From, Vector3 To, double Age);
}
