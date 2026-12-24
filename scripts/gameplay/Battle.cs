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
    private readonly WaveScript _script;
    private readonly WaveSpawner _spawner;
    private readonly Random _random;
    private LevelPart? _part;
    private bool _hadFinale;

    /// <param name="sister">Who plays.</param>
    /// <param name="seed">The same seed and the same input give the same fight.</param>
    /// <param name="script">Who comes when. The level of the game when left out.</param>
    /// <param name="startsAt">Second of the session to begin with, for trying out a later beat.</param>
    public Battle(SisterId sister, int seed, WaveScript? script = null, double startsAt = 0)
    {
        Elapsed = startsAt;
        _script = script ?? WaveScript.NightRoad;
        _spawner = new WaveSpawner(_script);
        Sister = SisterStats.For(sister);
        Weapon = new Weapon(Sister.AttackSeconds, Sister.ImpactDelaySeconds);
        _random = new Random(seed);
        Foreman = new Foreman(_random, Sister.KnuckleDamage);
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

    /// <summary>Hits that got through the guard.</summary>
    public int HitsTaken { get; private set; }

    /// <summary>The most machines that fell in one blow, everything that burst with them included.</summary>
    public int MostAtOnce { get; private set; }

    /// <summary>1 to 3.</summary>
    public int Beat => _part?.Beat ?? 1;

    /// <summary>The camera travels to the next beat.</summary>
    public bool IsOnRail => _part is { IsRail: true };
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
        var kills = Score.Kills;
        StepPlayer(deltaSeconds, input.GuardHeld);
        StepLevel(deltaSeconds);
        StepPowers(deltaSeconds, input.SpecialPressed);
        Attack(deltaSeconds, input);
        var enemySeconds = IsMidnight ? deltaSeconds * Tuning.MidnightSpeed : deltaSeconds;
        StepProjectiles(enemySeconds);
        StepEnemies(enemySeconds, deltaSeconds);
        StepForeman(enemySeconds, deltaSeconds);
        StartNextAttack(enemySeconds);
        MostAtOnce = Math.Max(MostAtOnce, Score.Kills - kills);
        if (Score.Multiplier != multiplier)
        {
            Raise(BattleEventKind.MultiplierChanged, Vector3.Zero, Score.Multiplier);
        }

        if (Foreman.State == ForemanState.Down)
        {
            End(SessionOutcome.Victory);
        }
        else if (Vitals.IsDown)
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
        var enemy = Array.Find(_enemies, static enemy => !enemy.IsActive);
        if (enemy == null)
        {
            return null;
        }

        EnemyBrain.Enter(enemy, kind, lane, distance, _random);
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

        if (!_script.IsComboResting(Elapsed) && Score.Step(deltaSeconds))
        {
            Raise(BattleEventKind.ComboLost, Vector3.Zero, 0);
        }

        if (Elapsed >= Tuning.FinaleSeconds)
        {
            StartFinale();
        }
    }

    /// <summary>Beats, rail moves and new enemies.</summary>
    private void StepLevel(double deltaSeconds)
    {
        var part = _script.PartAt(Elapsed);
        if (part != _part)
        {
            _part = part;
            if (part.IsRail)
            {
                StartRail(part.Beat);
            }
            else
            {
                Raise(BattleEventKind.BeatStarted, Vector3.Zero, part.Beat);
            }

            if (part.HasForeman)
            {
                Foreman.Arrive();
                Raise(BattleEventKind.ForemanArrived, Foreman.PlaceOf(ForemanPart.Body), (float)Foreman.ArrivalSeconds);
            }
        }

        _spawner.Step(deltaSeconds, Elapsed, EnemiesAlive);
        while (_spawner.Take(Elapsed, EnemiesAlive, _random.Next(Lanes.Count) + 1) is { } order)
        {
            Spawn(order.Kind, order.Lane, order.Distance);
        }
    }

    /// <summary>A breath between two beats: everybody runs away, the air is clear and a pip comes back.</summary>
    private void StartRail(int beat)
    {
        Raise(BattleEventKind.RailStarted, Vector3.Zero, beat);
        foreach (var enemy in _enemies)
        {
            if (enemy.IsFighting)
            {
                enemy.Enter(EnemyState.Retreat);
                Raise(BattleEventKind.EnemyRetreated, enemy.Position, 0, enemy);
            }
        }

        EnemiesAlive = 0;
        ClearSlag();
        if (Vitals.Heal(Tuning.RailPips))
        {
            Raise(BattleEventKind.PipReturned, Vector3.Zero, Vitals.Pips);
        }
    }

    /// <summary>Everybody gets to fire one ultimate at the end. It comes only once.</summary>
    private void StartFinale()
    {
        if (_hadFinale)
        {
            return;
        }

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

        Foreman.Settle();
        foreach (var slag in _projectiles)
        {
            slag.Settle();
        }

        // The player reads whole seconds, so whole seconds are paid.
        var seconds = outcome == SessionOutcome.Victory ? (int)Math.Ceiling(TimeLeft) : 0;
        Score.AwardFlat(Vitals.Pips * Tuning.EndBonusPerPip + seconds * Tuning.EndBonusPerSecond);
        Raise(BattleEventKind.SessionEnded, Vector3.Zero, (float)outcome);
    }

    private void Raise(BattleEventKind kind, Vector3 position, float value, Enemy? enemy = null) =>
        _events.Add(new BattleEvent(kind, position, value, enemy?.Slot ?? -1, enemy?.Kind ?? default));
}
