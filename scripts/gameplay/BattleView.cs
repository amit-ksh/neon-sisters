using System;
using Godot;
using NeonSisters.Core;
using NeonSisters.Fx;

namespace NeonSisters.Gameplay;

/// <summary>
/// Runs a <see cref="Battle"/> and shows it: reads the player through the Router, steps the simulation at a fixed rate,
/// passes every battle event on and blends positions between two steps. Battle coordinates are local to this node.
/// </summary>
public partial class BattleView : Node3D
{
    private const int MaximumStepsPerFrame = 5;
    private const float AimedDistance = 12;

    /// <summary>How long the street stays in the picture after the last blow.</summary>
    private const double CurtainSeconds = 1.7;
    private const double TimeUpCurtainSeconds = 0.8;

    private readonly FixedStepper _stepper = new(Tuning.StepSeconds, MaximumStepsPerFrame);
    private readonly StepInput _input = new();
    private readonly EnemyView[] _enemies = new EnemyView[Tuning.MaximumEnemies];
    private readonly ProjectileView[] _projectiles = new ProjectileView[Tuning.MaximumProjectiles];
    private InputRouter? _router;
    private ShakyCamera? _camera;
    private ForemanView? _foreman;
    private BotPlayer? _bot;
    private double _sinceEnd;

    /// <summary>Every event of every step, in order.</summary>
    public event Action<BattleEvent>? EventRaised;

    /// <summary>A fight begins or is over: nothing of the last one may stay in the picture.</summary>
    public event Action? Emptied;

    public Battle? Battle { get; private set; }

    /// <summary>How far the ride along the road is in this picture, between the last step and the next.</summary>
    public float BeatsPassed { get; private set; }

    /// <summary>Drawn effects, in battle coordinates.</summary>
    public EffectPool Effects { get; } = new();

    /// <summary>Lumps of broken machines, in battle coordinates.</summary>
    public ScrapPile Scrap { get; } = new();

    /// <summary>Hit-stop and slow motion.</summary>
    public TimeFeel Pace { get; } = new();

    /// <summary>Length of this frame for everything that moves with the fight: 0 in a pause, less in slow motion.</summary>
    public double PictureSeconds => Pace.PictureSeconds;

    /// <summary>The fight is over, and what happened last was seen.</summary>
    public bool IsCurtainDown => Battle is { Outcome: not SessionOutcome.Running } battle
        && _sinceEnd >= (battle.Outcome == SessionOutcome.TimeUp ? TimeUpCurtainSeconds : CurtainSeconds);

    /// <summary>A place on the way of the aim, in battle coordinates. The sister turns to it.</summary>
    public Vector3 AimedAt { get; private set; } = new(0, 1.5f, -AimedDistance);

    /// <summary>Holds the fight while the picture goes on.</summary>
    public bool IsPaused { get; set; }

    /// <summary>The fight goes on in this frame: not held and not over.</summary>
    public bool IsRunning => !IsPaused && Battle is { Outcome: SessionOutcome.Running };

    public override void _Ready()
    {
        _router = GetNode<InputRouter>("/root/Router");
        _camera = GetNode<ShakyCamera>("%Camera");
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
    }

    /// <param name="sister">Who fights.</param>
    /// <param name="seed">The same seed brings the same enemies.</param>
    /// <param name="bot">Plays instead of the visitor when given.</param>
    /// <param name="startsAt">Second of the session to begin with.</param>
    public void Begin(SisterId sister, int seed, BotProfile? bot = null, double startsAt = 0)
    {
        Battle = new Battle(sister, seed, null, startsAt);
        _bot = bot == null ? null : new BotPlayer(bot, (GlobalTransform.AffineInverse() * _camera!.Rest.Origin).ToNumerics(), seed);
        IsPaused = false;
        _sinceEnd = 0;
        EmptyThePicture();
        _stepper.Reset();
        _input.Clear();
    }

    /// <summary>Ends the fight without a result and empties the street.</summary>
    public void Clear()
    {
        Battle = null;
        EmptyThePicture();
        foreach (var enemy in _enemies)
        {
            enemy.Hide();
        }

        foreach (var projectile in _projectiles)
        {
            projectile.Hide();
        }

        _foreman!.Hide();
    }

    public override void _Process(double delta)
    {
        if (Battle == null)
        {
            Pace.Rest();
            return;
        }

        // Real time: a player who leaves now does not hold up the end.
        _sinceEnd += Battle.Outcome == SessionOutcome.Running ? 0 : delta;
        if (IsPaused)
        {
            Pace.Rest();
        }
        else
        {
            Pace.Step(delta);
        }

        Effects.Step(PictureSeconds);
        if (!IsPaused)
        {
            StepBattle(Battle, Pace.FightSeconds);
        }

        BeatsPassed = RoadRide.BeatsPassed(WaveScript.NightRoad, Math.Max(0, Battle.Elapsed - (1 - _stepper.Blend) * Tuning.StepSeconds));
        Scrap.Step(PictureSeconds, BeatsPassed);

        for (var slot = 0; slot < _enemies.Length; slot++)
        {
            var view = _enemies[slot];
            view.Show(Battle.Enemies[slot], _stepper.Blend, PictureSeconds, Effects);
            view.Position += Vector3.Up * RoadRide.Rise(BeatsPassed, -view.Position.Z);
        }

        for (var slot = 0; slot < _projectiles.Length; slot++)
        {
            _projectiles[slot].Show(Battle.Projectiles[slot], _stepper.Blend, Effects);
        }

        _foreman!.Show(Battle.Foreman, PictureSeconds, Effects);
    }

    private void EmptyThePicture()
    {
        Effects.Clear();
        Scrap.Clear();
        Pace.Reset();
        Emptied?.Invoke();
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
                EventRaised?.Invoke(item);
            }
        }
    }

    private AimRay ReadAim()
    {
        var toLocal = GlobalTransform.AffineInverse();
        var origin = toLocal * _camera!.Rest.Origin;
        var direction = toLocal.Basis * _camera.DirectionOf(_router!.AimPoint);
        return new AimRay(origin.ToNumerics(), direction.ToNumerics());
    }
}
