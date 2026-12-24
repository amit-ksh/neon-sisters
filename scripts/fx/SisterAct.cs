using System;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>Decides what a sister does in the fight: what happened a moment ago, or else what she is doing now.</summary>
public sealed class SisterAct(SisterId sister)
{
    public const double HurtSeconds = 0.35;
    public const double SpecialSeconds = 0.6;

    /// <summary>The gunner lowers the kettle when no rivet has left it for this long.</summary>
    public const double KettleSeconds = 0.3;

    /// <summary>The bruiser keeps the bell up this long after a swing, a little longer than until the next one.</summary>
    public const double BellSeconds = 1.05;

    private double _untilHurtEnds;
    private double _untilSpecialEnds;
    private double _untilAttackEnds;
    private bool _startsAnew;

    public SisterMood Mood { get; private set; } = SisterMood.Idle;

    /// <summary>Since the mood began. For the bruiser's attack: since the last swing began.</summary>
    public double Seconds { get; private set; }

    public void Note(BattleEventKind kind, float value)
    {
        switch (kind)
        {
            case BattleEventKind.ShotFired or BattleEventKind.JarFired:
                _untilAttackEnds = KettleSeconds;
                break;
            case BattleEventKind.SwingStarted:
                _untilAttackEnds = BellSeconds;
                _startsAnew = Mood == SisterMood.Attack;
                break;
            case BattleEventKind.PlayerHurt:
                _untilHurtEnds = HurtSeconds;
                _startsAnew = Mood == SisterMood.Hurt;
                break;
            // The ultimate is a time in which she attacks, not a gesture of its own.
            case BattleEventKind.PowerStarted when (PowerKind)(int)value == PowerKind.Special:
                _untilSpecialEnds = SpecialSeconds;
                break;
        }
    }

    public void Step(double deltaSeconds, bool isGuarding, bool isOnRail, SessionOutcome outcome)
    {
        _untilHurtEnds = Math.Max(0, _untilHurtEnds - deltaSeconds);
        _untilSpecialEnds = Math.Max(0, _untilSpecialEnds - deltaSeconds);
        _untilAttackEnds = Math.Max(0, _untilAttackEnds - deltaSeconds);
        var mood = After(outcome) ?? (_untilHurtEnds > 0 ? SisterMood.Hurt
            : _untilSpecialEnds > 0 ? SisterMood.Special
            : isGuarding ? SisterMood.Guard
            : _untilAttackEnds > 0 ? SisterMood.Attack
            : isOnRail ? SisterMood.Run
            : SisterMood.Idle);
        if (mood == Mood && !_startsAnew)
        {
            Seconds += deltaSeconds;
            return;
        }

        // Coming out of a guard, the bell is already on its way back.
        Seconds = mood == SisterMood.Attack && sister == SisterId.Oda ? BellSeconds - _untilAttackEnds : 0;
        Mood = mood;
        _startsAnew = false;
    }

    /// <summary>What she does when the fight is over, or null while it goes on.</summary>
    public static SisterMood? After(SessionOutcome outcome) => outcome switch
    {
        SessionOutcome.Victory => SisterMood.Cheer,
        SessionOutcome.KnockedOut => SisterMood.Defeat,
        SessionOutcome.TimeUp => SisterMood.Chosen,
        _ => null
    };
}
