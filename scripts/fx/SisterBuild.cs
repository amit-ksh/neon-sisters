using System.Numerics;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>
/// The skeleton of a sister in metres. She looks along +z, so her right side is −x. Arms and weapon live in the space of
/// the torso, whose origin is the waist.
/// </summary>
public sealed record SisterBuild
{
    /// <summary>A bell: small, round, with big boots.</summary>
    public static readonly SisterBuild Tansy = new()
    {
        HipHeight = 0.60f, HipSide = 0.12f, Thigh = 0.255f, Shin = 0.255f, Ankle = 0.10f,
        Neck = new Vector3(0, 0.40f, 0.01f), Shoulder = new Vector3(0.19f, 0.31f, 0), UpperArm = 0.23f, Forearm = 0.24f,
        RightGrip = new Vector3(0, -0.02f, -0.24f), LeftGrip = new Vector3(0.02f, -0.13f, 0.03f), Muzzle = new Vector3(0, 0.07f, 0.46f)
    };

    /// <summary>A door: tall, square shoulders, a long straight coat.</summary>
    public static readonly SisterBuild Oda = new()
    {
        HipHeight = 0.92f, HipSide = 0.13f, Thigh = 0.42f, Shin = 0.42f, Ankle = 0.10f,
        Neck = new Vector3(0, 0.50f, 0.01f), Shoulder = new Vector3(0.29f, 0.40f, 0), UpperArm = 0.30f, Forearm = 0.31f,
        RightGrip = Vector3.Zero, LeftGrip = new Vector3(0, 0.34f, 0), Muzzle = new Vector3(0, 0.95f, 0.15f)
    };

    public required float HipHeight { get; init; }

    /// <summary>From the middle to a hip.</summary>
    public required float HipSide { get; init; }
    public required float Thigh { get; init; }
    public required float Shin { get; init; }

    /// <summary>Height of the ankle above the ground.</summary>
    public required float Ankle { get; init; }
    public required Vector3 Neck { get; init; }

    /// <summary>The left one. The right one is its mirror image.</summary>
    public required Vector3 Shoulder { get; init; }
    public required float UpperArm { get; init; }
    public required float Forearm { get; init; }

    /// <summary>Where the hands hold the weapon, in its own space.</summary>
    public required Vector3 RightGrip { get; init; }
    public required Vector3 LeftGrip { get; init; }

    /// <summary>Where rivets and rings leave the weapon.</summary>
    public required Vector3 Muzzle { get; init; }

    public static SisterBuild For(SisterId id) => id == SisterId.Tansy ? Tansy : Oda;
}
