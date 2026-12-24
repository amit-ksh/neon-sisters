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
        var target = FirstInLine(aim, Sister.Reach);
        _shots++;
        if (_shots % Tuning.JarEvery == 0)
        {
            Raise(BattleEventKind.JarFired, target.Point, 0, target.Enemy);
            Burst(target.Point, Tuning.JarReach, Jar);
            return;
        }

        Raise(BattleEventKind.ShotFired, target.Point, 0, target.Enemy);
        var rivet = new Blow(Sister.Damage, Sister.ArmouredShare);
        if (target.Enemy != null)
        {
            Hit(target.Enemy, rivet, target.Point);
        }
        else if (target.Slag != null)
        {
            ShootDown(target.Slag);
        }
        else if (target.Part is { } part)
        {
            HitForeman(part, rivet, target.Point);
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
        var target = FirstInLine(aim, reach);
        var centre = target.IsEmpty ? aim.At(EmptySwingDistance) : aim.At(aim.Along(target.Point));
        Raise(IsGreatToll ? BattleEventKind.GreatTollLanded : BattleEventKind.SwingLanded, centre, reach);
        SwingAtForeman(aim, reach);
        foreach (var enemy in _enemies)
        {
            if (enemy.IsFighting && (IsMidnight || IsUnder(aim, enemy.Position, enemy.Stats.Radius + reach)))
            {
                Hit(enemy, SwingBlow(enemy.Distance), HitPoint(enemy.Position, enemy.Stats.Radius, aim));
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

    /// <summary>One swing hits him once, but during Midnight several times, wherever the player aims.</summary>
    private void SwingAtForeman(AimRay aim, float reach)
    {
        var blow = SwingBlow(Foreman.Distance);
        if (IsMidnight)
        {
            for (var hit = 0; hit < Tuning.MidnightHits; hit++)
            {
                HitForeman(ForemanPart.Face, blow, Foreman.PlaceOf(ForemanPart.Face));
            }
        }
        else if (Foreman.PartUnder(aim, reach) is { } part)
        {
            HitForeman(part, blow, HitPoint(Foreman.PlaceOf(part), Foreman.RadiusOf(part), aim));
        }
    }

    private Blow SwingBlow(float distance)
    {
        var range = distance <= Tuning.CloseRange ? Tuning.CloseDamage : distance > Tuning.FarRange ? Tuning.FarDamage : 1f;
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

        if (Foreman.PartNear(centre, reach) is { } part)
        {
            HitForeman(part, blow, centre);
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

        if (Foreman.PartNear(source.Position, stats.BlastReach) != null)
        {
            HitForeman(ForemanPart.Face, new Blow(stats.BlastDamage), source.Position);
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

    private ShotTarget FirstInLine(AimRay aim, float reach)
    {
        var target = new ShotTarget(EndOfMiss(aim));
        var way = float.PositiveInfinity;
        if (NearestEnemy(aim, reach) is { } enemy)
        {
            target = new ShotTarget(HitPoint(enemy.Position, enemy.Stats.Radius, aim), Enemy: enemy);
            way = aim.Along(enemy.Position);
        }

        if (NearestSlag(aim, reach) is { } slag && aim.Along(slag.Position) < way)
        {
            target = new ShotTarget(slag.Position, Slag: slag);
            way = aim.Along(slag.Position);
        }

        if (Foreman.PartUnder(aim, reach) is { } part && aim.Along(Foreman.PlaceOf(part)) < way)
        {
            target = new ShotTarget(HitPoint(Foreman.PlaceOf(part), Foreman.RadiusOf(part), aim), Part: part);
        }

        return target;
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
    private static Vector3 HitPoint(Vector3 centre, float radius, AimRay aim)
    {
        var side = aim.At(aim.Along(centre)) - centre;
        var length = side.Length();
        return centre + (length > radius ? side * (radius / length) : side) - aim.Direction * radius;
    }

    /// <summary>A missed shot ends on the ground or far away.</summary>
    private static Vector3 EndOfMiss(AimRay aim) =>
        aim.At(aim.Direction.Y < 0 ? Math.Min(ShotRange, -aim.Origin.Y / aim.Direction.Y) : ShotRange);

    /// <summary>The first thing in line of an attack: one of the three, or nothing. Point = where a rivet ends.</summary>
    private readonly record struct ShotTarget(Vector3 Point, Enemy? Enemy = null, Projectile? Slag = null, ForemanPart? Part = null)
    {
        public bool IsEmpty => Enemy == null && Slag == null && Part == null;
    }
}
