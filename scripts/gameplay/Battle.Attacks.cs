using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>What the player's own weapon does, and everything that hits enemies.</summary>
public sealed partial class Battle
{
    /// <summary>Where Oda's ring appears when no enemy is under it.</summary>
    private const float EmptySwingDistance = 9f;
    private const float ShotRange = 60f;

    private static readonly Blow Jar = new(Damage: 3f, ArmourStrip: 2f);

    private int _shots;
    private int _swingsInARow;
    private double _sinceSwing = double.PositiveInfinity;

    /// <summary>The swing under way is a great toll.</summary>
    public bool IsGreatToll { get; private set; }

    private void Attack(double deltaSeconds, in BattleInput input)
    {
        _sinceSwing += deltaSeconds;
        Weapon.Step(deltaSeconds, input.AttackHeld, input.GuardHeld);
        if (Sister.Id == SisterId.Tansy)
        {
            if (Weapon.Landed)
            {
                Shoot(input.Aim);
            }

            return;
        }

        if (Weapon.Started)
        {
            StartSwing(input.Aim);
        }

        if (Weapon.Landed)
        {
            Swing(input.Aim);
        }
    }

    /// <summary>One rivet hits the first thing in line, or one jar bursts on it.</summary>
    private void Shoot(AimRay aim)
    {
        var enemy = NearestEnemy(aim, Sister.Reach);
        var slag = NearestSlag(aim, Sister.Reach);
        if (enemy != null && slag != null)
        {
            var isSlagFirst = aim.Along(slag.Position) < aim.Along(enemy.Position);
            enemy = isSlagFirst ? null : enemy;
            slag = isSlagFirst ? slag : null;
        }

        var end = enemy != null ? HitPoint(enemy, aim) : slag?.Position ?? EndOfMiss(aim);
        _shots++;
        if (_shots % Tuning.JarEvery == 0)
        {
            Raise(BattleEventKind.JarFired, end, 0, enemy);
            Burst(end, Tuning.JarReach, Jar);
            return;
        }

        Raise(BattleEventKind.ShotFired, end, 0, enemy);
        if (enemy != null)
        {
            Hit(enemy, new Blow(Sister.Damage, Sister.ArmouredShare), end);
        }
        else if (slag != null)
        {
            ShootDown(slag);
        }
    }

    private void StartSwing(AimRay aim)
    {
        _swingsInARow = _sinceSwing <= Tuning.SwingChainSeconds + Epsilon ? _swingsInARow + 1 : 1;
        _sinceSwing = 0;
        IsGreatToll = _swingsInARow == Tuning.GreatTollEvery;
        if (IsGreatToll)
        {
            _swingsInARow = 0;
        }

        Raise(BattleEventKind.SwingStarted, aim.At(EmptySwingDistance), SwingReach);
    }

    private float SwingReach => IsGreatToll ? Tuning.GreatTollReach : Sister.Reach;

    /// <summary>One ring: hits everything under it at any distance, and during Midnight every enemy.</summary>
    private void Swing(AimRay aim)
    {
        var reach = SwingReach;
        var nearest = NearestEnemy(aim, reach)?.Position ?? NearestSlag(aim, reach)?.Position;
        var centre = aim.At(nearest is { } position ? aim.Along(position) : EmptySwingDistance);
        Raise(IsGreatToll ? BattleEventKind.GreatTollLanded : BattleEventKind.SwingLanded, centre, reach);
        foreach (var enemy in _enemies)
        {
            if (enemy.IsFighting && (IsMidnight || IsUnder(aim, enemy.Position, enemy.Stats.Radius + reach)))
            {
                Hit(enemy, SwingBlow(enemy), HitPoint(enemy, aim));
            }
        }

        foreach (var slag in _projectiles)
        {
            if (slag.IsIncoming && IsUnder(aim, slag.Position, Tuning.SlagRadius + reach))
            {
                ShootDown(slag);
            }
        }
    }

    private Blow SwingBlow(Enemy enemy)
    {
        var range = enemy.Distance <= Tuning.CloseRange ? Tuning.CloseDamage : enemy.Distance > Tuning.FarRange ? Tuning.FarDamage : 1f;
        return new Blow(Sister.Damage * range, Sister.ArmouredShare, Sister.ArmourStrip, IsGreatToll ? Tuning.GreatTollStunSeconds : 0);
    }

    /// <summary>A jam jar hits everything around a point.</summary>
    private void Burst(Vector3 centre, float reach, in Blow blow)
    {
        Raise(BattleEventKind.JarBurst, centre, reach);
        foreach (var enemy in _enemies)
        {
            if (enemy.IsFighting && Vector3.Distance(centre, enemy.Position) <= reach + enemy.Stats.Radius)
            {
                Hit(enemy, blow, enemy.Position);
            }
        }

        foreach (var slag in _projectiles)
        {
            if (slag.IsIncoming && Vector3.Distance(centre, slag.Position) <= reach + Tuning.SlagRadius)
            {
                ShootDown(slag);
            }
        }
    }

    private void Hit(Enemy enemy, in Blow blow, Vector3 point)
    {
        var hadArmour = enemy.Armour > 0;
        var damage = hadArmour ? blow.Damage * blow.ArmouredShare : blow.Damage;
        enemy.Armour = Math.Max(0, enemy.Armour - blow.ArmourStrip);
        enemy.Health -= damage;
        enemy.SecondsSinceHit = 0;
        Score.KeepAlive();
        Raise(BattleEventKind.EnemyHit, point, damage, enemy);
        if (hadArmour)
        {
            Raise(enemy.Armour > 0 ? BattleEventKind.ArmourHit : BattleEventKind.ArmourBroken, point, enemy.Armour, enemy);
        }

        if (enemy.Health <= 0)
        {
            Kill(enemy);
        }
        else if (blow.StunSeconds > 0)
        {
            Stun(enemy, blow.StunSeconds);
        }
    }

    private void Kill(Enemy enemy)
    {
        var bonus = Sister.RangeMatters && enemy.Distance <= Tuning.CloseRange ? Tuning.CloseScoreBonus : 1;
        Score.CountKill();
        var points = Score.AwardCombo(enemy.Stats.Points, bonus);
        Raise(BattleEventKind.EnemyKilled, enemy.Position, 0, enemy);
        Raise(BattleEventKind.ScoreAwarded, enemy.Position, points, enemy);
        ChargeClapper(enemy.Stats.ClapperCharge);
        enemy.Enter(EnemyState.Inactive);
        EnemiesAlive--;
        if (enemy.Stats.BlastReach > 0)
        {
            Blast(enemy);
        }
    }

    /// <summary>A shot carboy takes its neighbours along, and other carboys pass it on. The fallen one is already out of the fight.</summary>
    private void Blast(Enemy source)
    {
        var stats = source.Stats;
        Raise(BattleEventKind.CarboyBurst, source.Position, stats.BlastReach, source);
        foreach (var enemy in _enemies)
        {
            if (enemy.IsFighting && Vector3.Distance(source.Position, enemy.Position) <= stats.BlastReach + enemy.Stats.Radius)
            {
                Hit(enemy, new Blow(stats.BlastDamage), enemy.Position);
            }
        }
    }

    private void ShootDown(Projectile slag)
    {
        slag.Remove();
        var points = Score.AwardCombo(Tuning.SlagPoints);
        Raise(BattleEventKind.SlagShotDown, slag.Position, 0);
        Raise(BattleEventKind.ScoreAwarded, slag.Position, points);
        ChargeClapper(Tuning.SlagCharge);
    }

    private Enemy? NearestEnemy(AimRay aim, float reach)
    {
        Enemy? nearest = null;
        foreach (var enemy in _enemies)
        {
            if (enemy.IsFighting
                && IsUnder(aim, enemy.Position, enemy.Stats.Radius + reach)
                && (nearest == null || aim.Along(enemy.Position) < aim.Along(nearest.Position)))
            {
                nearest = enemy;
            }
        }

        return nearest;
    }

    private Projectile? NearestSlag(AimRay aim, float reach)
    {
        Projectile? nearest = null;
        foreach (var slag in _projectiles)
        {
            if (slag.IsIncoming
                && IsUnder(aim, slag.Position, Tuning.SlagRadius + reach)
                && (nearest == null || aim.Along(slag.Position) < aim.Along(nearest.Position)))
            {
                nearest = slag;
            }
        }

        return nearest;
    }

    private static bool IsUnder(AimRay aim, Vector3 point, float reach) => aim.Along(point) > 0 && aim.Miss(point) <= reach;

    /// <summary>The point on the front of a body that is closest to the aim.</summary>
    private static Vector3 HitPoint(Enemy enemy, AimRay aim)
    {
        var radius = enemy.Stats.Radius;
        var side = aim.At(aim.Along(enemy.Position)) - enemy.Position;
        var length = side.Length();
        return enemy.Position + (length > radius ? side * (radius / length) : side) - aim.Direction * radius;
    }

    /// <summary>A missed shot ends on the ground or far away.</summary>
    private static Vector3 EndOfMiss(AimRay aim) =>
        aim.At(aim.Direction.Y < 0 ? Math.Min(ShotRange, -aim.Origin.Y / aim.Direction.Y) : ShotRange);
}
