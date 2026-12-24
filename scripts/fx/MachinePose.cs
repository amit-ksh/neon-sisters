using System;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>
/// How a machine holds itself in one drawing. There are twelve drawings a second, like in a painted film, while the place
/// of the machine moves with every frame.
/// </summary>
public readonly record struct MachinePose
{
    private const double StrikeSeconds = 0.3;
    private const double HurtSeconds = 0.17;

    /// <summary>A walking machine makes about one and a half strides a second.</summary>
    private const float DrawingsPerStride = 8;

    /// <summary>Degrees forward, towards the player.</summary>
    public float Lean { get; private init; }

    /// <summary>Degrees to the side.</summary>
    public float Roll { get; private init; }

    /// <summary>Height against its usual one. The breadth makes up for it.</summary>
    public float Squash { get; private init; }

    /// <summary>Metres towards the player.</summary>
    public float Lunge { get; private init; }

    /// <summary>Lid, cork or door: 0 shut, 1 wide open.</summary>
    public float Open { get; private init; }

    /// <summary>Arms: 0 hang, 1 as high as they go, −1 at the end of a blow.</summary>
    public float Swing { get; private init; }

    /// <summary>0 on the ground, 1 at the top of a hop.</summary>
    public float Air { get; private init; }

    /// <summary>Red eyes: this one attacks.</summary>
    public bool IsAlert { get; private init; }

    /// <summary>Runs away from the player.</summary>
    public bool IsTurned { get; private init; }

    public static MachinePose Of(EnemyState state, double stateSeconds, double telegraphProgress, double secondsSinceHit, float strides)
    {
        var drawing = (int)(stateSeconds * DrawingClock.PerSecond);
        var seconds = drawing / DrawingClock.PerSecond;
        var shake = drawing % 2 == 0 ? 1f : -1f;
        strides = MathF.Floor(strides * DrawingsPerStride) / DrawingsPerStride;
        var hop = MathF.Abs(MathF.Sin(strides * MathF.PI));
        var pose = state switch
        {
            EnemyState.Approach => new MachinePose { Lean = 10, Roll = MathF.Sin(strides * MathF.PI) * 6, Squash = 0.94f + 0.12f * hop, Air = hop, Open = 0.12f * hop },
            EnemyState.Telegraph => Announce((float)telegraphProgress, shake),
            EnemyState.Recover when seconds < StrikeSeconds => Strike((float)(seconds / StrikeSeconds)),
            EnemyState.Stunned => new MachinePose { Lean = -6, Roll = 11 * shake, Squash = 0.9f, Open = 0.4f, Swing = -0.2f },
            EnemyState.ThrownBack => new MachinePose { Lean = -34, Roll = 7 * shake, Squash = 1.05f, Open = 0.8f, Swing = 0.7f, Air = 1 },
            EnemyState.Retreat => new MachinePose { Lean = 14, Roll = MathF.Sin(strides * MathF.PI) * 9, Squash = 0.94f + 0.12f * hop, Air = hop, IsTurned = true },
            // It stands and breathes, two drawings up and two down.
            _ => new MachinePose { Squash = drawing / 3 % 2 == 0 ? 1f : 0.96f }
        };
        if (secondsSinceHit >= HurtSeconds)
        {
            return pose;
        }

        return pose with { Lean = pose.Lean - 16, Roll = pose.Roll + (secondsSinceHit < HurtSeconds / 2 ? 8 : -5), Squash = pose.Squash * 0.88f, Open = MathF.Max(pose.Open, 0.3f) };
    }

    /// <summary>It winds up: back, up, and more and more shaken.</summary>
    private static MachinePose Announce(float progress, float shake)
    {
        var drawn = MathF.Floor(progress * 12) / 12;
        var up = 1 - (1 - drawn) * (1 - drawn);
        return new MachinePose
        {
            Lean = -20 * up, Roll = shake * (1.5f + 4 * drawn), Squash = 1 + 0.14f * up, Open = up, Swing = up, Lunge = -0.12f * up, IsAlert = true
        };
    }

    /// <summary>It strikes in one drawing and takes the rest of the time to come back.</summary>
    private static MachinePose Strike(float way)
    {
        var left = 1 - way;
        return new MachinePose { Lean = 34 * left, Squash = 1 - 0.14f * left, Lunge = 0.7f * left, Open = 0.5f * left, Swing = -left, IsAlert = true };
    }
}
