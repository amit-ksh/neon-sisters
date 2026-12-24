using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>How the machines move (docs/GDD.md section 7). When they attack is decided by the <see cref="AttackDirector"/>.</summary>
internal static class EnemyBrain
{
    private const float WeavePerSecond = 3f;
    private const float PushMetresPerSecond = 18f;
    private const float RetreatMetresPerSecond = 14f;
    private const double RetreatSeconds = 1.5;
    private const float LanesPerSecond = 2f;

    /// <summary>Room between two machines that stand in the same lane.</summary>
    private const float QueueMetres = 0.2f;

    /// <summary>A lamp that comes in, or was blown away, floats this much higher per metre.</summary>
    private const float RisePerMetre = 0.3f;
    private const float Epsilon = 1e-3f;

    /// <summary>Puts a new enemy at the start of its way.</summary>
    /// <param name="enemy">The slot to fill.</param>
    /// <param name="kind">Which machine.</param>
    /// <param name="lane">1 to 5.</param>
    /// <param name="distance">Where a runner starts, or the spot a floating enemy goes to.</param>
    /// <param name="random">For the small differences between two machines.</param>
    public static void Enter(Enemy enemy, EnemyKind kind, int lane, float distance, Random random)
    {
        var stats = EnemyStats.For(kind);
        enemy.Generation++;
        enemy.Stats = stats;
        enemy.Lane = lane;
        enemy.LanePlace = lane;
        enemy.Health = stats.Health;
        enemy.Armour = stats.Armour;
        enemy.WeavePhase = (float)random.NextDouble() * MathF.Tau;
        enemy.Height = stats.CentreHeight + (float)random.NextDouble() * stats.HoverMetres;
        enemy.StopDistance = stats.IsRunner ? Tuning.FrontLine : distance;
        // It starts in the middle of a hop, so that the last one ends exactly where it stops.
        enemy.Strides = 1f - (distance + stats.EntryMetres - enemy.StopDistance) / stats.StrideMetres % 1f;
        enemy.SecondsSinceHit = double.PositiveInfinity;
        enemy.PushLeft = 0;
        enemy.Position = PlaceAt(enemy, distance + stats.EntryMetres);
        enemy.PreviousPosition = enemy.Position;
        enemy.Enter(EnemyState.Approach);
    }

    /// <summary>Goes on until it stands where it attacks. Who is blocked looks for a free lane, or queues when there is none.</summary>
    public static void Approach(Enemy enemy, ReadOnlySpan<Enemy> all, float deltaSeconds)
    {
        var stop = enemy.StopDistance;
        if (enemy.Stats.IsRunner && NextInLane(enemy, enemy.Lane, all) is { } ahead)
        {
            stop = ahead.Distance + ahead.Stats.Radius + enemy.Stats.Radius + QueueMetres;
            enemy.Lane = enemy.Distance <= stop + Epsilon ? FreeLane(enemy, all) : enemy.Lane;
        }

        var way = Math.Clamp(enemy.Distance - stop, 0f, enemy.Stats.Speed * deltaSeconds);
        var side = Math.Clamp(enemy.Lane - enemy.LanePlace, -LanesPerSecond * deltaSeconds, LanesPerSecond * deltaSeconds);
        enemy.LanePlace += side;
        enemy.WeavePhase += WeavePerSecond * deltaSeconds;
        Hop(enemy, way, deltaSeconds);
        enemy.Position = PlaceAt(enemy, enemy.Distance - way);
        if (enemy.Distance <= enemy.StopDistance + Epsilon && Math.Abs(side) < Epsilon && IsOnGround(enemy))
        {
            enemy.Enter(EnemyState.Ready);
        }
    }

    /// <summary>A lamp sways while it waits and aims.</summary>
    public static void Hover(Enemy enemy, float deltaSeconds)
    {
        enemy.WeavePhase += WeavePerSecond * deltaSeconds;
        enemy.Position = PlaceAt(enemy, enemy.Distance);
    }

    /// <summary>A stunned machine falls back on its feet.</summary>
    public static void Land(Enemy enemy, float deltaSeconds)
    {
        Hop(enemy, 0, deltaSeconds);
        enemy.Position = enemy.Position with { Y = HeightAt(enemy, enemy.Distance) };
    }

    /// <summary>Slides back after the Big Toll. Returns true when it is over.</summary>
    public static bool SlideBack(Enemy enemy, float deltaSeconds)
    {
        var way = Math.Min(enemy.PushLeft, PushMetresPerSecond * deltaSeconds);
        enemy.PushLeft -= way;
        enemy.Position = PlaceAt(enemy, enemy.Distance + way);
        return enemy.PushLeft <= 0;
    }

    /// <summary>Runs away when a beat is over, and is gone after a moment.</summary>
    public static void Retreat(Enemy enemy, float deltaSeconds)
    {
        var way = RetreatMetresPerSecond * deltaSeconds;
        Hop(enemy, way, deltaSeconds);
        enemy.Position = PlaceAt(enemy, enemy.Distance + way);
        if (enemy.StateSeconds >= RetreatSeconds)
        {
            enemy.Enter(EnemyState.Inactive);
        }
    }

    /// <summary>Counts the strides of a way. Without a way it finishes the hop it is in, so nobody hangs in the air.</summary>
    private static void Hop(Enemy enemy, float way, float deltaSeconds)
    {
        var stats = enemy.Stats;
        enemy.Strides = way > 0
            ? enemy.Strides + way / stats.StrideMetres
            : Math.Min(MathF.Ceiling(enemy.Strides - Epsilon), enemy.Strides + stats.Speed * deltaSeconds / stats.StrideMetres);
    }

    private static bool IsOnGround(Enemy enemy) => MathF.Ceiling(enemy.Strides - Epsilon) - enemy.Strides < Epsilon;

    private static Vector3 PlaceAt(Enemy enemy, float distance)
    {
        var weave = MathF.Sin(enemy.WeavePhase) * enemy.Stats.WeaveMetres * Lanes.Way(distance);
        return new Vector3(Lanes.X(enemy.LanePlace, distance) + weave, HeightAt(enemy, distance), -distance);
    }

    private static float HeightAt(Enemy enemy, float distance)
    {
        var rise = enemy.Stats.IsRunner ? 0f : Math.Max(0f, distance - enemy.StopDistance) * RisePerMetre;
        return enemy.Height + MathF.Abs(MathF.Sin(enemy.Strides * MathF.PI)) * enemy.Stats.HopMetres + rise;
    }

    /// <summary>The closest lane in which no runner is in front of this one, or its own lane when all are taken.</summary>
    private static int FreeLane(Enemy enemy, ReadOnlySpan<Enemy> all)
    {
        for (var way = 1; way < Lanes.Count; way++)
        {
            if (enemy.Lane - way >= 1 && NextInLane(enemy, enemy.Lane - way, all) == null)
            {
                return enemy.Lane - way;
            }

            if (enemy.Lane + way <= Lanes.Count && NextInLane(enemy, enemy.Lane + way, all) == null)
            {
                return enemy.Lane + way;
            }
        }

        return enemy.Lane;
    }

    /// <summary>The runner directly in front of this one, if it were in that lane.</summary>
    private static Enemy? NextInLane(Enemy enemy, int lane, ReadOnlySpan<Enemy> all)
    {
        Enemy? next = null;
        foreach (var other in all)
        {
            if (other.Lane == lane
                && other is { IsFighting: true, Stats.IsRunner: true }
                && other.Distance < enemy.Distance
                && (next == null || other.Distance > next.Distance))
            {
                next = other;
            }
        }

        return next;
    }
}
