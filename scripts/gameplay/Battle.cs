using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>
/// The whole fight as a simulation without Godot (docs/GDD.md). Call <see cref="Step"/> with a fixed time step, then
/// read the state and the <see cref="Events"/> of that step. Nothing is allocated after construction.
/// </summary>
public sealed class Battle
{
    /// <summary>Where Oda's ring appears when no enemy is under it.</summary>
    private const float EmptySwingDistance = 9f;
    private const float ShotRange = 60f;
    private const float WeavePerSecond = 3f;

    private readonly Enemy[] _enemies = new Enemy[Tuning.MaximumEnemies];
    private readonly BattleEventBuffer _events = new();
    private readonly WaveSpawner _spawner = new();
    private readonly Random _random;

    public Battle(SisterId sister, int seed)
    {
        Sister = SisterStats.For(sister);
        Weapon = new Weapon(Sister.AttackSeconds, Sister.ImpactDelaySeconds);
        _random = new Random(seed);
        for (var slot = 0; slot < _enemies.Length; slot++)
        {
            _enemies[slot] = new Enemy(slot);
        }
    }

    public SisterStats Sister { get; }
    public Weapon Weapon { get; }
    public Vitals Vitals { get; } = new();
    public ScoreKeeper Score { get; } = new();
    public ReadOnlySpan<Enemy> Enemies => _enemies;
    public ReadOnlySpan<BattleEvent> Events => _events.Items;
    public int EnemiesAlive { get; private set; }
    public double Elapsed { get; private set; }
    public double TimeLeft => Math.Max(0, Tuning.PlaySeconds - Elapsed);
    public SessionOutcome Outcome { get; private set; } = SessionOutcome.Running;

    public void Step(double deltaSeconds, in BattleInput input)
    {
        _events.Clear();
        if (Outcome != SessionOutcome.Running)
        {
            return;
        }

        Elapsed += deltaSeconds;
        Vitals.Step(deltaSeconds);
        var multiplier = Score.Multiplier;
        if (Score.Step(deltaSeconds))
        {
            Raise(BattleEventKind.ComboLost, Vector3.Zero, 0);
        }

        if (_spawner.Step(deltaSeconds, Elapsed, EnemiesAlive))
        {
            Spawn(EnemyKind.Clatterpail, _random.Next(Lanes.Count) + 1, WaveSpawner.SpawnDistance);
        }

        Attack(deltaSeconds, input);
        StepEnemies((float)deltaSeconds);
        if (Score.Multiplier != multiplier)
        {
            Raise(BattleEventKind.MultiplierChanged, Vector3.Zero, Score.Multiplier);
        }

        if (Vitals.IsDown)
        {
            End(SessionOutcome.KnockedOut);
        }
        else if (Elapsed >= Tuning.PlaySeconds)
        {
            End(SessionOutcome.TimeUp);
        }
    }

    /// <summary>Sends an enemy down a lane (1 to 5). Returns null when all slots are in use.</summary>
    internal Enemy? Spawn(EnemyKind kind, int lane, float distance)
    {
        var slot = Array.FindIndex(_enemies, static enemy => !enemy.IsActive);
        if (slot < 0)
        {
            return null;
        }

        var enemy = _enemies[slot];
        enemy.Generation++;
        enemy.Stats = EnemyStats.For(kind);
        enemy.Lane = lane;
        enemy.Health = enemy.Stats.Health;
        enemy.Armour = enemy.Stats.Armour;
        enemy.WeavePhase = (float)_random.NextDouble() * MathF.Tau;
        enemy.Strides = 0;
        enemy.SecondsSinceHit = double.PositiveInfinity;
        enemy.Position = InLane(enemy, distance);
        enemy.PreviousPosition = enemy.Position;
        enemy.Enter(EnemyState.Approach);
        EnemiesAlive++;
        Raise(BattleEventKind.EnemySpawned, enemy.Position, 0, enemy);
        return enemy;
    }

    private void Attack(double deltaSeconds, in BattleInput input)
    {
        Weapon.Step(deltaSeconds, input.AttackHeld, input.GuardHeld);
        var isTansy = Sister.Id == SisterId.Tansy;
        if (!isTansy && Weapon.Started)
        {
            Raise(BattleEventKind.SwingStarted, input.Aim.At(EmptySwingDistance), 0);
        }

        if (!Weapon.Landed)
        {
            return;
        }

        if (isTansy)
        {
            Shoot(input.Aim);
        }
        else
        {
            Swing(input.Aim);
        }
    }

    /// <summary>One rivet: hits the nearest enemy in line.</summary>
    private void Shoot(AimRay aim)
    {
        var target = Nearest(aim);
        Raise(BattleEventKind.ShotFired, target == null ? EndOfMiss(aim) : HitPoint(target, aim), 0, target);
        if (target != null)
        {
            Hit(target, aim);
        }
    }

    /// <summary>One ring: hits every enemy under it, at any distance.</summary>
    private void Swing(AimRay aim)
    {
        var nearest = Nearest(aim);
        Raise(BattleEventKind.SwingLanded, aim.At(nearest == null ? EmptySwingDistance : aim.Along(nearest.Position)), Sister.Reach);
        foreach (var enemy in _enemies)
        {
            if (enemy.IsActive && IsAimedAt(enemy, aim))
            {
                Hit(enemy, aim);
            }
        }
    }

    private Enemy? Nearest(AimRay aim)
    {
        Enemy? nearest = null;
        foreach (var enemy in _enemies)
        {
            if (enemy.IsActive && IsAimedAt(enemy, aim) && (nearest == null || aim.Along(enemy.Position) < aim.Along(nearest.Position)))
            {
                nearest = enemy;
            }
        }

        return nearest;
    }

    private bool IsAimedAt(Enemy enemy, AimRay aim) =>
        aim.Along(enemy.Position) > 0 && aim.Miss(enemy.Position) <= enemy.Stats.Radius + Sister.Reach;

    private void Hit(Enemy enemy, AimRay aim)
    {
        var damage = Sister.Damage;
        if (Sister.RangeMatters)
        {
            damage *= enemy.Distance <= Tuning.CloseRange ? Tuning.CloseDamage : enemy.Distance > Tuning.FarRange ? Tuning.FarDamage : 1f;
        }

        if (enemy.Armour > 0)
        {
            damage *= Sister.ArmouredShare;
            enemy.Armour = Math.Max(0, enemy.Armour - Sister.ArmourStrip);
        }

        enemy.Health -= damage;
        enemy.SecondsSinceHit = 0;
        Score.KeepAlive();
        Raise(BattleEventKind.EnemyHit, HitPoint(enemy, aim), damage, enemy);
        if (enemy.Health <= 0)
        {
            Kill(enemy);
        }
    }

    private void Kill(Enemy enemy)
    {
        var bonus = Sister.RangeMatters && enemy.Distance <= Tuning.CloseRange ? Tuning.CloseScoreBonus : 1;
        Score.CountKill();
        var points = Score.AwardCombo(enemy.Stats.Points, bonus);
        Raise(BattleEventKind.EnemyKilled, enemy.Position, 0, enemy);
        Raise(BattleEventKind.ScoreAwarded, enemy.Position, points, enemy);
        enemy.Enter(EnemyState.Inactive);
        EnemiesAlive--;
    }

    private void StepEnemies(float deltaSeconds)
    {
        foreach (var enemy in _enemies)
        {
            if (!enemy.IsActive)
            {
                continue;
            }

            enemy.PreviousPosition = enemy.Position;
            enemy.StateSeconds += deltaSeconds;
            enemy.SecondsSinceHit += deltaSeconds;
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
                    HurtPlayer(enemy);
                    break;
                case EnemyState.Recover when enemy.StateSeconds >= enemy.Stats.RecoverSeconds:
                    enemy.Enter(EnemyState.Ready);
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

    private void HurtPlayer(Enemy enemy)
    {
        if (Vitals.Hurt(enemy.Stats.AttackPips, Elapsed < Tuning.SafetyNetSeconds) is not { } lost)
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

        Raise(BattleEventKind.PlayerHurt, enemy.Position, lost, enemy);
    }

    private void End(SessionOutcome outcome)
    {
        Outcome = outcome;
        foreach (var enemy in _enemies)
        {
            // Nothing moves any more, so there is nothing to blend between, and nobody announces a hit that never comes.
            enemy.PreviousPosition = enemy.Position;
            enemy.SecondsSinceHit = double.PositiveInfinity;
            if (enemy.State == EnemyState.Telegraph)
            {
                enemy.Enter(EnemyState.Recover);
            }
        }

        Score.AwardFlat(Vitals.Pips * Tuning.EndBonusPerPip);
        Raise(BattleEventKind.SessionEnded, Vector3.Zero, (float)outcome);
    }

    private void Raise(BattleEventKind kind, Vector3 position, float value, Enemy? enemy = null) =>
        _events.Add(new BattleEvent(kind, position, value, enemy?.Slot ?? -1, enemy?.Kind ?? default));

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
