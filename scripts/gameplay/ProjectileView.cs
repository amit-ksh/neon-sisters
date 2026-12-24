using Godot;

namespace NeonSisters.Gameplay;

/// <summary>Simple picture of one lump of slag until build step 12: a glowing ball, cream once it was sent back.</summary>
public partial class ProjectileView : MeshInstance3D
{
    private static readonly Color Slag = new("ff9a2e");
    private static readonly Color Returned = new("fff1cf");

    private readonly StandardMaterial3D _glow = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };

    public override void _Ready()
    {
        Mesh = new SphereMesh { Radius = Tuning.SlagRadius, Height = 2f * Tuning.SlagRadius, RadialSegments = 16, Rings = 8 };
        MaterialOverride = _glow;
        Hide();
    }

    /// <summary>Copies the slot into the picture. <paramref name="blend"/> is the way from the last step to the next.</summary>
    public void Show(Projectile projectile, float blend)
    {
        Visible = projectile.IsActive;
        if (projectile.IsActive)
        {
            Position = projectile.PreviousPosition.ToGodot().Lerp(projectile.Position.ToGodot(), blend);
            _glow.AlbedoColor = projectile.IsIncoming ? Slag : Returned;
        }
    }
}
