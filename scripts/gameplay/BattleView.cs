using System;
using Godot;
using NeonSisters.Fx;
using NeonSisters.Core;

namespace NeonSisters.Gameplay;

/// <summary>
/// Runs a <see cref="Battle"/> and shows it: reads the player through the Router, steps the simulation at a fixed rate,
/// passes every battle event on and blends positions between two steps. Battle coordinates are local to this node.
/// </summary>
public partial class BattleView : Node3D
{
    private const int MaximumStepsPerFrame = 5;
    private const float AimedDistance = 12;

    private readonly FixedStepper _stepper = new(Tuning.StepSeconds, MaximumStepsPerFrame);
    private readonly StepInput _input = new();
    private readonly EnemyView[] _enemies = new EnemyView[Tuning.MaximumEnemies];
    private readonly ProjectileView[] _projectiles = new ProjectileView[Tuning.MaximumProjectiles];
    private InputRouter? _router;
    private Camera3D? _camera;
    private readonly ScrapPile _scrap = new();
    private readonly ScrapView _scrapView = new() { Name = "Scrap" };
    private ForemanView? _foreman;
    private BotPlayer? _bot;

    /// <summary>Every event of every step, in order.</summary>
    public event Action<BattleEvent>? EventRaised;

    public Battle? Battle { get; private set; }

    /// <summary>How far the ride along the road is in this picture, between the last step and the next.</summary>
    public float BeatsPassed { get; private set; }

    /// <summary>A place on the way of the aim, in battle coordinates. The sister turns to it.</summary>
    public Vector3 AimedAt { get; private set; } = new(0, 1.5f, -AimedDistance);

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

        _foreman = new ForemanView { Name = "Foreman" };
        AddChild(_foreman);
        AddChild(_scrapView);
    }

    /// <param name="sister">Who fights.</param>
    /// <param name="seed">The same seed brings the same enemies.</param>
    /// <param name="bot">Plays instead of the visitor when given.</param>
    /// <param name="startsAt">Second of the session to begin with.</param>
    public void Begin(SisterId sister, int seed, BotProfile? bot = null, double startsAt = 0)
    {
        Battle = new Battle(sister, seed, null, startsAt);
        _bot = bot == null ? null : new BotPlayer(bot, (GlobalTransform.AffineInverse() * _camera!.GlobalPosition).ToNumerics(), seed);
        _scrap.Clear();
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

        _foreman!.Hide();
        _scrap.Clear();
        _scrapView.Show(_scrap);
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

        BeatsPassed = RoadRide.BeatsPassed(WaveScript.NightRoad, Math.Max(0, Battle.Elapsed - (1 - _stepper.Blend) * Tuning.StepSeconds));
        if (!IsPaused)
        {
            _scrap.Step(delta, BeatsPassed);
        }

        for (var slot = 0; slot < _enemies.Length; slot++)
        {
            var view = _enemies[slot];
            view.Show(Battle.Enemies[slot], _stepper.Blend, delta);
            view.Position += Vector3.Up * RoadRide.Rise(BeatsPassed, -view.Position.Z);
        }

        for (var slot = 0; slot < _projectiles.Length; slot++)
        {
            _projectiles[slot].Show(Battle.Projectiles[slot], _stepper.Blend);
        }

        _foreman!.Show(Battle.Foreman, delta);
        _scrapView.Show(_scrap);
    }

    private void StepBattle(Battle battle, double delta)
    {
        _input.AddFrame(ReadAim(), _router!.ShootPressed, _router.ShootHeld, _router.ShieldHeld, _router.SpecialPressed);
        for (var steps = _stepper.Advance(delta); steps > 0; steps--)
        {
            var input = _input.Take();
            input = _bot?.Step(Tuning.StepSeconds, battle) ?? input;
            AimedAt = input.Aim.At(AimedDistance).ToGodot();
            battle.Step(Tuning.StepSeconds, input);
            foreach (var item in battle.Events)
            {
                Breakage.Note(item, _scrap);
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
