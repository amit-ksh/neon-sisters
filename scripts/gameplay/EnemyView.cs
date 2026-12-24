using System;
using Godot;
using NeonSisters.Core;
using NeonSisters.Fx;

namespace NeonSisters.Gameplay;

/// <summary>The picture of one enemy slot: one model for each kind of machine, and a red ring that closes before an attack.</summary>
public partial class EnemyView : Node3D
{
    private const float RingStart = 3f;

    /// <summary>It closes to just outside the body, where it can still be seen.</summary>
    private const float RingEnd = 1.25f;

    private readonly MachineModel[] _models = new MachineModel[Enum.GetValues<EnemyKind>().Length];
    private readonly HitFlash _flash = new();
    private int _generation;

    public override void _Ready()
    {
        for (var kind = 0; kind < _models.Length; kind++)
        {
            _models[kind] = MachineModel.Of((EnemyKind)kind, GetIndex() * 0.37f);
            _models[kind].Name = ((EnemyKind)kind).ToString();
            AddChild(_models[kind]);
        }

        Hide();
    }

    /// <summary>Copies the slot into the picture.</summary>
    /// <param name="enemy">The slot.</param>
    /// <param name="blend">The way from the last step to the next.</param>
    /// <param name="deltaSeconds">Length of the frame.</param>
    /// <param name="effects">Shows the ring.</param>
    public void Show(Enemy enemy, float blend, double deltaSeconds, EffectPool effects)
    {
        Visible = enemy.IsActive;
        if (!enemy.IsActive)
        {
            return;
        }

        if (enemy.Generation != _generation)
        {
            _generation = enemy.Generation;
            _flash.Reset();
        }

        Position = enemy.PreviousPosition.ToGodot().Lerp(enemy.Position.ToGodot(), blend);
        for (var kind = 0; kind < _models.Length; kind++)
        {
            _models[kind].Visible = kind == (int)enemy.Kind;
        }

        var model = _models[(int)enemy.Kind];
        model.Show(enemy);
        model.IsFlashing = _flash.Step(deltaSeconds, enemy.SecondsSinceHit) && !Launch.Options.Calm;
        if (enemy.State == EnemyState.Telegraph)
        {
            var size = enemy.Stats.Radius * Mathf.Lerp(RingStart, RingEnd, (float)enemy.TelegraphProgress);
            effects.Hold(DangerRing.At(Position.ToNumerics(), size, enemy.StateSeconds));
        }
    }
}
