using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>What the enemies do, and what reaches the sister.</summary>
public sealed partial class Battle
{
    private const double ReturnFlightSeconds = 0.45;
    private const int SlagPips = 1;

    /// <summary>Where slag lands: just in front of the sister.</summary>
    private static readonly Vector3 SlagTarget = new(-1.0f, 1.2f, -3.2f);
    private static readonly Vector3 SlagArch = new(0f, 1.6f, 0f);
    private static readonly Blow ReturnedSlag = new(Damage: 4f);

    private readonly AttackDirector _director = new();

    /// <param name="deltaSeconds">Time for the enemies, which runs slowly at midnight.</param>
    /// <param name="realSeconds">Time for the player, who sees how long a hit flashes.</param>
    private void StepEnemies(double deltaSeconds, double realSeconds)
    {
        foreach (var enemy in _enemies)
        {
            if (!enemy.IsActive)
            {
                continue;
            }

            enemy.PreviousPosition = enemy.Position;
            if (enemy.State == EnemyState.Retreat)
            {
                // The next beat does not wait for midnight to end, so neither may they.
                enemy.StateSeconds += realSeconds;
                EnemyBrain.Retreat(enemy, (float)realSeconds);
                continue;
            }

            enemy.StateSeconds += deltaSeconds;
            enemy.SecondsSinceHit += realSeconds;
            switch (enemy.State)
            {
                case EnemyState.Approach:
                    EnemyBrain.Approach(enemy, _enemies, (float)deltaSeconds);
                    break;
                case EnemyState.Telegraph when enemy.StateSeconds >= enemy.Stats.TelegraphSeconds:
                    DoAttack(enemy);
                    break;
                case EnemyState.Recover when enemy.StateSeconds >= enemy.Stats.RecoverSeconds:
                    enemy.Enter(EnemyState.Ready);
                    break;
                case EnemyState.Stunned when enemy.StateSeconds >= enemy.StunLeft:
                    enemy.Enter(EnemyState.Approach);
                    break;
                case EnemyState.Stunned when enemy.PushLeft > 0:
                    // The Big Toll threw it back just before.
                    EnemyBrain.SlideBack(enemy, (float)deltaSeconds);
                    break;
                case EnemyState.Stunned:
                    EnemyBrain.Land(enemy, (float)deltaSeconds);
                    break;
                case EnemyState.Ready or EnemyState.Telegraph or EnemyState.Recover when !enemy.Stats.IsRunner:
                    EnemyBrain.Hover(enemy, (float)deltaSeconds);
                    break;
                case EnemyState.ThrownBack:
                    if (EnemyBrain.SlideBack(enemy, (float)deltaSeconds))
                    {
                        enemy.Enter(EnemyState.Approach);
                    }

                    break;
            }
        }
    }

    private void DoAttack(Enemy enemy)
    {
        enemy.Enter(EnemyState.Recover);
        if (enemy.Stats.Attack == EnemyAttack.Lob)
        {
            Lob(enemy);
            return;
        }

        Raise(BattleEventKind.EnemyAttacked, enemy.Position, enemy.Stats.AttackPips, enemy);
        if (enemy.Stats.Attack == EnemyAttack.Burst)
        {
            // It got through: it hurts the sister, not its neighbours, and gives no points.
            Raise(BattleEventKind.CarboyBurst, enemy.Position, enemy.Stats.BlastReach, enemy);
            enemy.Enter(EnemyState.Inactive);
            EnemiesAlive--;
        }

        Receive(enemy.Stats.AttackPips, enemy.Position);
    }

    /// <summary>
    /// Lets the next enemy announce its attack, as soon as the director allows one: a heavy one first, so that it is not
    /// lost among the pails, otherwise whoever has waited longest.
    /// </summary>
    private void StartNextAttack(double enemySeconds)
    {
        _director.Step(enemySeconds);
        var telegraphs = 0;
        Enemy? next = null;
        foreach (var enemy in _enemies)
        {
            telegraphs += enemy.State == EnemyState.Telegraph ? 1 : 0;
            if (enemy.State == EnemyState.Ready
                && (next == null || ComesBefore(enemy, next))
                && !LandsTooClose(enemy.Stats.SecondsToImpact))
            {
                next = enemy;
            }
        }

        var gap = AttackDirector.Adjust(_script.GapAt(Elapsed), Vitals.Pips, Vitals.SecondsUnhurt);
        if (next == null || !_director.MayStart(gap, telegraphs))
        {
            return;
        }

        _director.CountStart();
        next.Enter(EnemyState.Telegraph);
        Raise(BattleEventKind.TelegraphStarted, next.Position, (float)next.Stats.TelegraphSeconds, next);
    }

    private static bool ComesBefore(Enemy one, Enemy other) => one.Stats.AttackPips != other.Stats.AttackPips
        ? one.Stats.AttackPips > other.Stats.AttackPips
        : one.StateSeconds > other.StateSeconds;

    /// <summary>True when something else would reach the sister at nearly the same time.</summary>
    private bool LandsTooClose(double secondsToImpact)
    {
        foreach (var enemy in _enemies)
        {
            if (enemy.State == EnemyState.Telegraph && IsClose(enemy.Stats.SecondsToImpact - enemy.StateSeconds))
            {
                return true;
            }
        }

        foreach (var slag in _projectiles)
        {
            if (slag.IsIncoming && IsClose(slag.SecondsLeft))
            {
                return true;
            }
        }

        for (var number = 0; number < Foreman.HitsToCome; number++)
        {
            if (IsClose(Foreman.SecondsToHit(number)))
            {
                return true;
            }
        }

        return false;

        // A step more, because every landing is counted in whole steps.
        bool IsClose(double other) => Math.Abs(other - secondsToImpact) < AttackDirector.LandingSpacing + Tuning.StepSeconds;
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

    internal Projectile? Lob(Enemy owner) => Lob(owner.Slot, owner.Generation, owner.Position, SlagArch, owner);

    /// <summary>Throws a lump of slag at the sister. Without a free slot nothing flies.</summary>
    private Projectile? Lob(int ownerSlot, int ownerGeneration, Vector3 from, Vector3 arch, Enemy? owner = null)
    {
        var slag = Array.Find(_projectiles, static projectile => !projectile.IsActive);
        if (slag == null)
        {
            return null;
        }

        slag.Launch(ownerSlot, ownerGeneration, from, SlagTarget, arch, Tuning.SlagFlightSeconds);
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

            var isOwnerThere = IsInFight(slag.OwnerSlot, slag.OwnerGeneration);
            if (slag.IsIncoming)
            {
                Raise(BattleEventKind.SlagLanded, slag.Position, SlagPips);
                if (Receive(SlagPips, slag.Position) == GuardResult.Perfect)
                {
                    slag.SendBack(isOwnerThere ? PlaceOfSlot(slag.OwnerSlot) : slag.From, SlagArch / 2f, ReturnFlightSeconds);
                    Raise(BattleEventKind.SlagReturned, slag.Position, (float)ReturnFlightSeconds);
                    continue;
                }
            }
            else if (isOwnerThere)
            {
                HitSlot(slag.OwnerSlot, ReturnedSlag, ReturnedSlag);
            }

            slag.Remove();
        }
    }

    private void ClearSlag()
    {
        foreach (var slag in _projectiles)
        {
            if (slag.IsIncoming)
            {
                slag.Remove();
                Raise(BattleEventKind.SlagCleared, slag.Position, 0);
            }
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

        HitsTaken++;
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
