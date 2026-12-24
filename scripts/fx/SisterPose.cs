using System;
using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>One drawing of a sister. Angles in degrees, places in metres; see <see cref="SisterBuild"/> for the spaces.</summary>
public readonly record struct SisterPose
{
    /// <summary>How much lower her hips are than when she stands.</summary>
    public float Crouch { get; init; }

    /// <summary>Upper body forward.</summary>
    public float Lean { get; init; }

    /// <summary>Upper body to her left.</summary>
    public float Turn { get; init; }

    /// <summary>Upper body to the side.</summary>
    public float Roll { get; init; }

    /// <summary>Chin down.</summary>
    public float Nod { get; init; }
    public float HeadTurn { get; init; }
    public float HeadRoll { get; init; }

    /// <summary>Origin of the weapon, in front of the waist.</summary>
    public Vector3 Weapon { get; init; }

    /// <summary>Turns of the weapon around x, y and z.</summary>
    public Vector3 WeaponTurn { get; init; }

    /// <summary>1 = the left hand holds the weapon, 0 = it is at <see cref="FreeHand"/>.</summary>
    public float Hold { get; init; }
    public Vector3 FreeHand { get; init; }

    /// <summary>Feet: x is outward, y up, z forward.</summary>
    public Vector3 LeftFoot { get; init; }
    public Vector3 RightFoot { get; init; }

    /// <summary>The hem of the coat swings forward.</summary>
    public float Sway { get; init; }
    public SisterFace Face { get; init; }

    /// <summary>A drawing between two others. The face is the one of the second.</summary>
    public static SisterPose Between(in SisterPose from, in SisterPose to, float way)
    {
        way = Math.Clamp(way, 0, 1);
        return new SisterPose
        {
            Crouch = float.Lerp(from.Crouch, to.Crouch, way),
            Lean = float.Lerp(from.Lean, to.Lean, way),
            Turn = float.Lerp(from.Turn, to.Turn, way),
            Roll = float.Lerp(from.Roll, to.Roll, way),
            Nod = float.Lerp(from.Nod, to.Nod, way),
            HeadTurn = float.Lerp(from.HeadTurn, to.HeadTurn, way),
            HeadRoll = float.Lerp(from.HeadRoll, to.HeadRoll, way),
            Weapon = Vector3.Lerp(from.Weapon, to.Weapon, way),
            WeaponTurn = Vector3.Lerp(from.WeaponTurn, to.WeaponTurn, way),
            Hold = float.Lerp(from.Hold, to.Hold, way),
            FreeHand = Vector3.Lerp(from.FreeHand, to.FreeHand, way),
            LeftFoot = Vector3.Lerp(from.LeftFoot, to.LeftFoot, way),
            RightFoot = Vector3.Lerp(from.RightFoot, to.RightFoot, way),
            Sway = float.Lerp(from.Sway, to.Sway, way),
            Face = to.Face
        };
    }
}
