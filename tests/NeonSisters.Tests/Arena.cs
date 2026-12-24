using System;
using System.Collections.Generic;
using System.Numerics;
using NeonSisters.Gameplay;

namespace NeonSisters.Tests;

/// <summary>Shared tools for the tests of the fight.</summary>
internal static class Arena
{
    public const double Dt = Tuning.StepSeconds;

    /// <summary>Where the camera is.</summary>
    public static readonly Vector3 Eye = new(0, 2.2f, 0);

    /// <summary>A fight in which nobody comes by itself, and who is put there attacks as soon as the spacing rules allow it.</summary>
    public static Battle EmptyStreet(SisterId sister, int seed = 1) => new(sister, seed, WaveScript.EmptyStreet);

    public static BattleInput Idle => AimAt(Eye + Vector3.UnitY, attack: false);
    public static BattleInput FireIntoTheAir => AimAt(Eye + Vector3.UnitY);
    public static BattleInput PalmUp => AimAt(Eye + Vector3.UnitY, attack: false, guard: true);
    public static BattleInput VictorySign => new(AimRay.Toward(Eye, Eye + Vector3.UnitY), false, false, true);

    public static BattleInput AimAt(Vector3 target, bool attack = true, bool guard = false) =>
        new(AimRay.Toward(Eye, target), attack, guard, false);

    /// <summary>Runs the battle and returns how often each kind of event came.</summary>
    public static Dictionary<BattleEventKind, int> Run(Battle battle, double seconds, Func<BattleInput> input)
    {
        var counts = new Dictionary<BattleEventKind, int>();
        foreach (var kind in Enum.GetValues<BattleEventKind>())
        {
            counts[kind] = 0;
        }

        for (var step = 0; step < Math.Round(seconds / Dt); step++)
        {
            battle.Step(Dt, input());
            foreach (var item in battle.Events)
            {
                counts[item.Kind]++;
            }
        }

        return counts;
    }

    /// <summary>Counts the events of the last step.</summary>
    public static int Count(Battle battle, BattleEventKind kind)
    {
        var count = 0;
        foreach (var item in battle.Events)
        {
            count += item.Kind == kind ? 1 : 0;
        }

        return count;
    }

    /// <summary>A clatterpail that stands still at a place of our choice and never attacks.</summary>
    public static Enemy Put(Battle battle, float x, float distance, float health = 2f, float armour = 0f)
    {
        var enemy = battle.Spawn(EnemyKind.Clatterpail, 3, distance)!;
        enemy.Stats = enemy.Stats with { Speed = 0f, WeaveMetres = 0f, HopMetres = 0f };
        enemy.Health = health;
        enemy.Armour = armour;
        enemy.Position = new Vector3(x, enemy.Stats.CentreHeight, -distance);
        enemy.PreviousPosition = enemy.Position;
        enemy.Enter(EnemyState.Recover);
        enemy.StateSeconds = -999;
        return enemy;
    }
}
