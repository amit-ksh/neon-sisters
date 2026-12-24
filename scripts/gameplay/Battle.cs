using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>
/// The whole fight as a simulation without Godot (docs/GDD.md). Call <see cref="Step"/> with a fixed time step, then
/// read the state and the <see cref="Events"/> of that step. Nothing is allocated after construction.
/// </summary>
public sealed partial class Battle
{
    private const double Epsilon = 1e-9;

    private readonly Enemy[] _enemies = new Enemy[Tuning.MaximumEnemies];
    private readonly Projectile[] _projectiles = new Projectile[Tuning.MaximumProjectiles];
    private readonly BattleEventBuffer _events = new();
    private readonly WaveSpawner _spawner = new();
    private readonly Random _random;
    private bool _hadFinale;

    public Battle(SisterId sister, int seed)
    {
        Sister = SisterStats.For(sister);
        Weapon = new Weapon(Sister.AttackSeconds, Sister.ImpactDelaySeconds);
        _random = new Random(seed);
        for (var slot = 0; slot < _enemies.Length; slot++)
        {
            _enemies[slot] = new Enemy(slot);
        }

        for (var slot = 0; slot < _projectiles.Length; slot++)
        {
            _projectiles[slot] = new Projectile(slot);
        }
    }

    public SisterStats Sister { get; }
    public Weapon Weapon { get; }
    public Vitals Vitals { get; } = new();
    public Guard Guard { get; } = new();
    public Clapper Clapper { get; } = new();
    public ScoreKeeper Score { get; } = new();
    public ReadOnlySpan<Enemy> Enemies => _enemies;
    public ReadOnlySpan<Projectile> Projectiles => _projectiles;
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
        var multiplier = Score.Multiplier;
        StepPlayer(deltaSeconds, input.GuardHeld);
        if (_spawner.Step(deltaSeconds, Elapsed, EnemiesAlive))
        {
            Spawn(EnemyKind.Clatterpail, _random.Next(Lanes.Count) + 1, WaveSpawner.SpawnDistance);
        }

        StepPowers(deltaSeconds, input.SpecialPressed);
        Attack(deltaSeconds, input);
        var enemySeconds = IsMidnight ? deltaSeconds * Tuning.MidnightSpeed : deltaSeconds;
        StepEnemies((float)enemySeconds, deltaSeconds);
        StepProjectiles(enemySeconds);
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
        enemy.PushLeft = 0;
        enemy.SecondsSinceHit = double.PositiveInfinity;
        enemy.Position = InLane(enemy, distance);
        enemy.PreviousPosition = enemy.Position;
        enemy.Enter(EnemyState.Approach);
        EnemiesAlive++;
        Raise(BattleEventKind.EnemySpawned, enemy.Position, 0, enemy);
        return enemy;
    }

    private void StepPlayer(double deltaSeconds, bool isPalmOpen)
    {
        Vitals.Step(deltaSeconds);
        if (Guard.Step(deltaSeconds, isPalmOpen))
        {
            Raise(BattleEventKind.GuardReturned, Vector3.Zero, Guard.Charges);
        }

        if (Score.Step(deltaSeconds))
        {
            Raise(BattleEventKind.ComboLost, Vector3.Zero, 0);
        }

        if (!_hadFinale && Elapsed >= Tuning.FinaleSeconds)
        {
            StartFinale();
        }
    }

    /// <summary>Everybody gets to fire one ultimate at the end.</summary>
    private void StartFinale()
    {
        _hadFinale = true;
        Raise(BattleEventKind.FinaleStarted, Vector3.Zero, 0);
        ChargeClapper(Clapper.Full);
    }

    private void ChargeClapper(float gain)
    {
        var ready = Clapper.Add(gain);
        if (ready != PowerKind.None)
        {
            Raise(BattleEventKind.ClapperReady, Vector3.Zero, (float)ready);
        }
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

        foreach (var slag in _projectiles)
        {
            slag.Settle();
        }

        Score.AwardFlat(Vitals.Pips * Tuning.EndBonusPerPip);
        Raise(BattleEventKind.SessionEnded, Vector3.Zero, (float)outcome);
    }

    private void Raise(BattleEventKind kind, Vector3 position, float value, Enemy? enemy = null) =>
        _events.Add(new BattleEvent(kind, position, value, enemy?.Slot ?? -1, enemy?.Kind ?? default));
}
