using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>Where the player aims: a line from the eye of the camera into the street. Direction has length 1.</summary>
public readonly record struct AimRay(Vector3 Origin, Vector3 Direction)
{
    public static AimRay Toward(Vector3 origin, Vector3 target)
    {
        var way = target - origin;
        var length = way.Length();
        return new AimRay(origin, length > 0 && float.IsFinite(length) ? way / length : -Vector3.UnitZ);
    }

    public Vector3 At(float along) => Origin + Direction * along;

    /// <summary>How far along the ray a point lies. Negative = behind the camera.</summary>
    public float Along(Vector3 point) => Vector3.Dot(point - Origin, Direction);

    /// <summary>How far the ray passes a point.</summary>
    public float Miss(Vector3 point) => (point - At(Along(point))).Length();
}
