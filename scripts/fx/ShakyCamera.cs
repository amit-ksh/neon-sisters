using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>
/// The camera of the fight. Heavy blows shake the picture but never the aim: whoever asks where the player points, or
/// where something stands on the screen, gets the answer of the camera at rest.
/// </summary>
public partial class ShakyCamera : Camera3D
{
    private Transform3D _rest;

    public Shake Shake { get; } = new();

    /// <summary>Where the camera is without the shake, in the world.</summary>
    public Transform3D Rest => GetParentNode3D().GlobalTransform * _rest;

    public override void _Ready() => _rest = Transform;

    public void Step(double deltaSeconds)
    {
        Shake.Step(deltaSeconds);
        var angles = Shake.Angles.ToGodot() * (Mathf.Pi / 180);
        Transform = _rest * new Transform3D(Basis.FromEuler(angles), Vector3.Zero);
    }

    /// <summary>Direction into the world under a point of the picture.</summary>
    public Vector3 DirectionOf(Vector2 point) => (Rest.Basis * ProjectLocalRayNormal(point)).Normalized();

    /// <summary>Point of the picture on which a place in the world lies.</summary>
    public Vector2 PointOf(Vector3 place)
    {
        var size = GetViewport().GetVisibleRect().Size;
        var local = Rest.AffineInverse() * place;
        // The field of view is that of the height (Godot's default).
        var scale = size.Y / 2 / Mathf.Tan(Mathf.DegToRad(Fov) / 2) / Mathf.Max(0.05f, -local.Z);
        return size / 2 + new Vector2(local.X, -local.Y) * scale;
    }
}
