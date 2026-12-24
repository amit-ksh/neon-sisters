using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>What the enemies do, and what reaches the sister.</summary>
public sealed partial class Battle
{
    private const float WeavePerSecond = 3f;
    private const float PushMetresPerSecond = 18f;
    private const float SlagArchMetres = 1.6f;
    private const double ReturnFlightSeconds = 0.45;

    /// <summary>Where slag lands: just in front of the sister.</summary>
    private static readonly Vector3 SlagTarget = new(-1.0f, 1.2f, -3.2f);
    private static readonly Blow ReturnedSlag = new(Damage: 4f);

    /// <param name="deltaSeconds">Time for the enemies, which runs slowly at midnight.</param>
    /// <param name="realSeconds">Time for the player, who sees how long a hit flashes.</param>
    private void StepEnemies(float deltaSeconds, double realSeconds)
    {
        foreach (var enemy in _enemies)
        {
            if (!enemy.IsActive)
            {
                continue;
            }

            enemy.PreviousPosition = enemy.Position;
            enemy.StateSeconds += deltaSeconds;
            enemy.SecondsSinceHit += realSeconds;
            switch (enemy.State)
            {
                case EnemyState.Approach:
                    Approach(enemy, deltaSeconds);
                    break;
                case EnemyState.Ready when Telegraphs() < Tuning.MaximumTelegraphs:
                    enemy.Enter(EnemyState.Telegraph);
                    Raise(BattleEventKind.TelegraphStarted, enemy.Position, (float)enemy.Stats.TelegraphSeconds, enemy);
                    break;
                case EnemyState.Telegraph when enemy.StateSeconds >= enemy.Stats.TelegraphSeconds:
                    enemy.Enter(EnemyState.Recover);
                    Raise(BattleEventKind.EnemyAttacked, enemy.Position, enemy.Stats.AttackPips, enemy);
                    Receive(enemy.Stats.AttackPips, enemy.Position);
                    break;
                case EnemyState.Recover when enemy.StateSeconds >= enemy.Stats.RecoverSeconds:
                    enemy.Enter(EnemyState.Ready);
                    break;
                case EnemyState.Stunned:
                    SlideBack(enemy, deltaSeconds);
                    if (enemy.StateSeconds >= enemy.StunLeft)
                    {
                        enemy.Enter(EnemyState.Approach);
                    }

                    break;
                case EnemyState.ThrownBack:
                    if (SlideBack(enemy, deltaSeconds))
                    {
                        enemy.Enter(EnemyState.Approach);
                    }

                    break;
            }
        }
    }

    private int Telegraphs()
    {
        var count = 0;
        foreach (var enemy in _enemies)
        {
            count += enemy.State == EnemyState.Telegraph ? 1 : 0;
        }

        return count;
    }

    private static void Approach(Enemy enemy, float deltaSeconds)
    {
        var distance = Math.Max(Tuning.FrontLine, enemy.Distance - enemy.Stats.Speed * deltaSeconds);
        enemy.Strides += (enemy.Distance - distance) / enemy.Stats.StrideMetres;
        enemy.WeavePhase += WeavePerSecond * deltaSeconds;
        if (distance <= Tuning.FrontLine)
        {
            enemy.Strides = MathF.Ceiling(enemy.Strides);
            enemy.Enter(EnemyState.Ready);
        }

        enemy.Position = InLane(enemy, distance);
    }

    private static Vector3 InLane(Enemy enemy, float distance)
    {
        var stats = enemy.Stats;
        var weave = MathF.Sin(enemy.WeavePhase) * stats.WeaveMetres * Lanes.Way(distance);
        var hop = MathF.Abs(MathF.Sin(enemy.Strides * MathF.PI)) * stats.HopMetres;
        return new Vector3(Lanes.X(enemy.Lane, distance) + weave, stats.CentreHeight + hop, -distance);
    }

    /// <summary>The enemy forgets its attack and stands still. Afterwards it comes on again.</summary>
    private void Stun(Enemy enemy, double seconds)
    {
        enemy.StunLeft = seconds;
        enemy.Enter(EnemyState.Stunned);
        Raise(BattleEventKind.EnemyStunned, enemy.Position, (float)seconds, enemy);
    }

    private void ThrowBack(Enemy enemy, float metres)
    {
        enemy.PushLeft = metres;
        enemy.Enter(EnemyState.ThrownBack);
        Raise(BattleEventKind.EnemyThrownBack, enemy.Position, metres, enemy);
    }

    private static bool SlideBack(Enemy enemy, float deltaSeconds)
    {
        var way = Math.Min(enemy.PushLeft, PushMetresPerSecond * deltaSeconds);
        enemy.PushLeft -= way;
        enemy.Position = InLane(enemy, enemy.Distance + way);
        return enemy.PushLeft <= 0;
    }

    /// <summary>Throws a lump of slag at the sister. Without a free slot nothing flies.</summary>
    internal Projectile? Lob(Enemy owner)
    {
        var slag = Array.Find(_projectiles, static projectile => !projectile.IsActive);
        if (slag == null)
        {
            return null;
        }

        slag.Launch(owner, SlagTarget, SlagArchMetres, Tuning.SlagFlightSeconds);
        Raise(BattleEventKind.SlagLobbed, slag.Position, (float)Tuning.SlagFlightSeconds, owner);
        return slag;
    }

    private void StepProjectiles(double deltaSeconds)
    {
        foreach (var slag in _projectiles)
        {
            if (!slag.IsActive || !slag.Step(deltaSeconds))
            {
                continue;
            }

            var owner = _enemies[slag.OwnerSlot];
            var isOwnerThere = owner.IsActive && owner.Generation == slag.OwnerGeneration;
            if (slag.IsIncoming && Receive(1, slag.Position) == GuardResult.Perfect)
            {
                slag.SendBack(isOwnerThere ? owner.Position : slag.From, SlagArchMetres / 2f, ReturnFlightSeconds);
                Raise(BattleEventKind.SlagReturned, slag.Position, (float)ReturnFlightSeconds);
                continue;
            }

            if (slag.State == ProjectileState.Returning && isOwnerThere)
            {
                Hit(owner, ReturnedSlag, slag.Position);
            }

            slag.Remove();
        }
    }

    /// <summary>An attack reaches the sister: the guard takes it, or it hurts.</summary>
    /// <param name="pips">1 for a light and 2 for a heavy attack, in health as well as in guard charges.</param>
    /// <param name="from">Where it comes from.</param>
    private GuardResult Receive(int pips, Vector3 from)
    {
        var result = Guard.Take(pips);
        switch (result)
        {
            case GuardResult.Perfect:
                Raise(BattleEventKind.GuardPerfect, from, Guard.Charges);
                Raise(BattleEventKind.ScoreAwarded, from, Score.Award(Tuning.PerfectGuardPoints));
                ChargeClapper(Tuning.PerfectGuardCharge);
                break;
            case GuardResult.Blocked:
                Raise(BattleEventKind.GuardBlocked, from, Guard.Charges);
                break;
            case GuardResult.Broken:
                Raise(BattleEventKind.GuardBroken, from, 0);
                break;
            default:
                Hurt(pips, from);
                break;
        }

        return result;
    }

    private void Hurt(int pips, Vector3 from)
    {
        if (Vitals.Hurt(pips, Elapsed < Tuning.SafetyNetSeconds) is not { } lost)
        {
            return;
        }

        if (lost > 0)
        {
            Score.Punish();
        }
        else
        {
            Score.LoseCombo();
        }

        Raise(BattleEventKind.PlayerHurt, from, lost);
    }
}
