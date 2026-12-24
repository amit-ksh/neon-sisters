using System;
using Godot;
using NeonSisters.Core;

namespace NeonSisters.Gameplay;

/// <summary>
/// Runs a <see cref="Battle"/> and shows it: reads the player through the Router, steps the simulation at a fixed rate,
/// passes every battle event on and blends positions between two steps. Battle coordinates are local to this node.
/// </summary>
public partial class BattleView : Node3D
{
    private const int MaximumStepsPerFrame = 5;

    private readonly FixedStepper _stepper = new(Tuning.StepSeconds, MaximumStepsPerFrame);
    private readonly StepInput _input = new();
    private readonly EnemyView[] _enemies = new EnemyView[Tuning.MaximumEnemies];
    private readonly ProjectileView[] _projectiles = new ProjectileView[Tuning.MaximumProjectiles];
    private InputRouter? _router;
    private Camera3D? _camera;

    /// <summary>Every event of every step, in order.</summary>
    public event Action<BattleEvent>? EventRaised;

    public Battle? Battle { get; private set; }

    /// <summary>Holds the fight while the picture goes on.</summary>
    public bool IsPaused { get; set; }

    /// <summary>The fight goes on in this frame: not held and not over.</summary>
    public bool IsRunning => !IsPaused && Battle is { Outcome: SessionOutcome.Running };

    public override void _Ready()
    {
        _router = GetNode<InputRouter>("/root/Router");
        _camera = GetNode<Camera3D>("%Camera");
        for (var slot = 0; slot < _enemies.Length; slot++)
        {
            _enemies[slot] = new EnemyView { Name = $"Enemy{slot}" };
            AddChild(_enemies[slot]);
        }

        for (var slot = 0; slot < _projectiles.Length; slot++)
        {
            _projectiles[slot] = new ProjectileView { Name = $"Projectile{slot}" };
            AddChild(_projectiles[slot]);
        }
    }

    public void Begin(SisterId sister, int seed)
    {
        Battle = new Battle(sister, seed);
        IsPaused = false;
        _stepper.Reset();
        _input.Clear();
    }

    /// <summary>Ends the fight without a result and empties the street.</summary>
    public void Clear()
    {
        Battle = null;
        foreach (var enemy in _enemies)
        {
            enemy.Hide();
        }

        foreach (var projectile in _projectiles)
        {
            projectile.Hide();
        }
    }

    public override void _Process(double delta)
    {
        if (Battle == null)
        {
            return;
        }

        if (!IsPaused)
        {
            StepBattle(Battle, delta);
        }

        for (var slot = 0; slot < _enemies.Length; slot++)
        {
            _enemies[slot].Show(Battle.Enemies[slot], _stepper.Blend);
        }

        for (var slot = 0; slot < _projectiles.Length; slot++)
        {
            _projectiles[slot].Show(Battle.Projectiles[slot], _stepper.Blend);
        }
    }

    private void StepBattle(Battle battle, double delta)
    {
        _input.AddFrame(ReadAim(), _router!.ShootPressed, _router.ShootHeld, _router.ShieldHeld, _router.SpecialPressed);
        for (var steps = _stepper.Advance(delta); steps > 0; steps--)
        {
            battle.Step(Tuning.StepSeconds, _input.Take());
            foreach (var item in battle.Events)
            {
                EventRaised?.Invoke(item);
            }
        }
    }

    private AimRay ReadAim()
    {
        var toLocal = GlobalTransform.AffineInverse();
        var origin = toLocal * _camera!.ProjectRayOrigin(_router!.AimPoint);
        var direction = toLocal.Basis * _camera.ProjectRayNormal(_router.AimPoint);
        return new AimRay(origin.ToNumerics(), direction.ToNumerics());
    }
}
