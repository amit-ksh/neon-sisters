using System;
using System.Numerics;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>Where the fists of the boss are and how he holds himself, in one of twelve drawings a second.</summary>
public readonly record struct ForemanPose
{
    private const double StrikeSeconds = 0.42;
    private const float Side = 3f;

    /// <summary>Degrees forward.</summary>
    public float Lean { get; private init; }

    /// <summary>Degrees to the side.</summary>
    public float Roll { get; private init; }

    /// <summary>Both halves of the furnace door: 0 shut, 1 wide open.</summary>
    public float Door { get; private init; }

    /// <summary>Metres from the point on the ground where he stands: x right, y up, z towards the player.</summary>
    public Vector3 LeftFist { get; private init; }
    public Vector3 RightFist { get; private init; }

    /// <summary>The middle of the furnace fire, from the middle of his feet: up and forward.</summary>
    public const float FireHeight = 2f;
    public const float FireForward = 2.14f;

    /// <summary>His belly leans less than his head.</summary>
    public const float BellyShare = 0.6f;

    /// <summary>How far his body moves up (or down, when he ducks), so that the fire burns exactly where it can be hit.</summary>
    /// <param name="fireAt">Height of the place that can be hit.</param>
    public float BodyHeight(float fireAt)
    {
        var (sine, cosine) = MathF.SinCos(Lean * BellyShare * MathF.PI / 180);
        return fireAt - (FireHeight * cosine - FireForward * sine);
    }

    public static ForemanPose Of(Foreman foreman)
    {
        var drawing = (int)(foreman.StateSeconds * DrawingClock.PerSecond);
        var seconds = drawing / DrawingClock.PerSecond;
        var shake = drawing % 2 == 0 ? 1f : -1f;
        var isLeft = foreman.Attack == ForemanAttack.LeftSlam;
        // He breathes: two fists that rise and sink in turn.
        var breath = drawing / 4 % 2 == 0 ? 0.12f : -0.12f;
        var left = new Vector3(-Side, 1.2f + breath, 0.4f);
        var right = new Vector3(Side, 1.2f - breath, 0.4f);
        var pose = new ForemanPose { Lean = 14 * foreman.Lean, Roll = breath * 6, Door = foreman.IsDoorOpen ? 1 : 0, LeftFist = left, RightFist = right };
        switch (foreman.State)
        {
            case ForemanState.Announcing when foreman.Attack == ForemanAttack.Volley:
                // He holds his belly with both hands, and it is about to come out.
                var swell = (float)foreman.AnnounceProgress;
                return pose with
                {
                    Lean = -12 * swell, Roll = 2.5f * shake * swell, LeftFist = new Vector3(-2.2f, 1.9f, 1.4f), RightFist = new Vector3(2.2f, 1.9f, 1.4f)
                };
            case ForemanState.Throwing:
                return pose with { Lean = 7, Roll = shake, LeftFist = new Vector3(-2.7f, 1.7f, 1.1f), RightFist = new Vector3(2.7f, 1.7f, 1.1f) };
            case ForemanState.Announcing:
                // The knuckle hangs exactly where it can be hit, until the last moment.
                var raised = foreman.PlaceOf(ForemanPart.Knuckle);
                raised = new Vector3(isLeft ? -Side : Side, raised.Y, 0);
                pose = pose with { Roll = (isLeft ? -5 : 5) + shake * 1.5f * (float)foreman.AnnounceProgress };
                return isLeft ? pose with { LeftFist = raised } : pose with { RightFist = raised };
            case ForemanState.Resting when foreman.HasSlammed && seconds < StrikeSeconds:
                var struck = new Vector3(isLeft ? -Side + 0.7f : Side - 0.7f, 0.65f, 3.2f);
                pose = pose with { Lean = 24, Roll = isLeft ? 9 : -9 };
                return isLeft ? pose with { LeftFist = struck } : pose with { RightFist = struck };
            case ForemanState.Stunned:
                return pose with { Lean = 20, Roll = 7 * MathF.Sin(drawing * 0.9f), LeftFist = left with { Y = 0.6f }, RightFist = right with { Y = 0.6f } };
            default:
                return pose;
        }
    }
}
