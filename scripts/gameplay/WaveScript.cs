using System;
using static NeonSisters.Gameplay.EnemyKind;

namespace NeonSisters.Gameplay;

/// <summary>The timeline of a session as data: the parts of the level, who comes when, how many may be alive and how often they attack.</summary>
public sealed record WaveScript
{
    /// <summary>The combo timer stands still during a rail move and for this long after it.</summary>
    public const double ComboRestSeconds = 2.0;

    /// <summary>The level of the game (docs/GDD.md sections 8 and 11).</summary>
    public static readonly WaveScript NightRoad = new()
    {
        Parts =
        [
            new LevelPart(1, false, 0, 27), new LevelPart(1, true, 27, 30),
            new LevelPart(2, false, 30, 57), new LevelPart(2, true, 57, 60),
            new LevelPart(3, false, 60, Tuning.PlaySeconds)
        ],
        Limits = [(0, 2), (8, 4), (30, 5), (45, 7), (60, 3)],
        Paces = [new AttackPace(6, 2.6), new AttackPace(30, 2.2), new AttackPace(45, 1.8), new AttackPace(60, 1.8, FinalGap: 1.4)],
        Spawns =
        [
            new(1.0, Clatterpail, 22, 3),
            new(2.5, Clatterpail, 22, 2),
            new(4.5, Clatterpail, 24, 4),
            new(6.0, Clatterpail, 24, 2),
            new(7.5, Clatterpail, 26, 1), new(7.5, Clatterpail, 26, 4),
            new(9.0, Lamplugger, 18, 3),
            new(11.0, Clatterpail, 26, 2), new(11.0, Clatterpail, 26, 3),
            new(14.0, Clatterpail, 26, 1), new(14.0, Clatterpail, 26, 5),
            new(16.0, Lamplugger, 16, 4),
            new(18.0, Clatterpail, 26, 2), new(18.0, Clatterpail, 26, 3), new(18.0, Clatterpail, 26, 4),
            new(21.0, Clatterpail, 26, 1), new(21.0, Clatterpail, 26, 4),
            new(22.5, Lamplugger, 18, 2),

            new(30.5, Clatterpail, 24, 2), new(30.5, Clatterpail, 24, 5),
            new(31.0, Carboy, 24, 3), new(31.0, Clatterpail, 26, 4),
            new(34.0, Lamplugger, 17, 2),
            new(36.0, Boilerback, 18, 3),
            new(38.0, Clatterpail, 26, 1), new(38.0, Clatterpail, 26, 4),
            new(40.0, Carboy, 24, 4), new(40.0, Clatterpail, 24, 3),
            new(42.0, Lamplugger, 15, 5),
            new(44.0, Clatterpail, 26, 1), new(44.0, Clatterpail, 26, 3), new(44.0, Clatterpail, 26, 5),
            new(47.0, Boilerback, 18, 2), new(47.0, Lamplugger, 18, 4),
            new(49.0, Carboy, 24, 3), new(49.0, Clatterpail, 26, 2), new(49.0, Clatterpail, 26, 4),
            new(51.0, Clatterpail, 26, 1), new(51.0, Clatterpail, 26, 3), new(51.0, Clatterpail, 26, 5),
            new(53.0, Carboy, 22, 4), new(53.0, Clatterpail, 22, 5)
        ],
        HasFiller = true
    };

    /// <summary>A street in which nobody comes by itself. Who is put there attacks at once.</summary>
    public static readonly WaveScript EmptyStreet = new()
    {
        Parts = [new LevelPart(1, false, 0, Tuning.PlaySeconds)],
        Limits = [(0, Tuning.MaximumEnemies)],
        Paces = [new AttackPace(0, 0)],
        Spawns = []
    };

    public required LevelPart[] Parts { get; init; }

    /// <summary>From which second on how many enemies may be alive.</summary>
    public required (double From, int Enemies)[] Limits { get; init; }

    /// <summary>In the order of time. Before the first one nobody attacks.</summary>
    public required AttackPace[] Paces { get; init; }

    /// <summary>In the order of time.</summary>
    public required SpawnOrder[] Spawns { get; init; }

    /// <summary>Sends an extra clatterpail when nobody is left.</summary>
    public bool HasFiller { get; init; }

    public LevelPart PartAt(double second)
    {
        foreach (var part in Parts)
        {
            if (second < part.End)
            {
                return part;
            }
        }

        return Parts[^1];
    }

    public int LimitAt(double second)
    {
        var enemies = 0;
        foreach (var limit in Limits)
        {
            enemies = second >= limit.From ? limit.Enemies : enemies;
        }

        return enemies;
    }

    /// <summary>The attack gap for a player who needs neither mercy nor pride. Null while nobody may attack.</summary>
    public double? GapAt(double second)
    {
        double? gap = null;
        foreach (var pace in Paces)
        {
            if (second >= pace.From)
            {
                var way = Math.Min(1, (second - pace.From) / (Tuning.PlaySeconds - pace.From));
                gap = double.Lerp(pace.Gap, pace.FinalGap ?? pace.Gap, way);
            }
        }

        return gap;
    }

    /// <summary>True while the combo cannot run out, because there was nothing to hit.</summary>
    public bool IsComboResting(double second)
    {
        var part = PartAt(second);
        return part.IsRail || (part.Start > 0 && second - part.Start < ComboRestSeconds);
    }
}
