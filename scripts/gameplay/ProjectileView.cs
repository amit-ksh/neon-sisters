using Godot;
using NeonSisters.Fx;

namespace NeonSisters.Gameplay;

/// <summary>The picture of one lump of slag: a hot lump with a tail of flames, mint once it was sent back.</summary>
public partial class ProjectileView : Node3D
{
    private const float SizeShare = 2.1f;

    /// <summary>Copies the slot into the picture. <paramref name="blend"/> is the way from the last step to the next.</summary>
    public void Show(Projectile projectile, float blend, EffectPool effects)
    {
        if (!projectile.IsActive)
        {
            return;
        }

        var way = projectile.Position - projectile.PreviousPosition;
        effects.Hold(new Effect
        {
            Drawing = Drawing.Slag,
            Paint = projectile.IsIncoming ? EffectPaint.Slag : EffectPaint.Mint,
            Place = System.Numerics.Vector3.Lerp(projectile.PreviousPosition, projectile.Position, blend),
            Size = Tuning.SlagRadius * SizeShare,
            // The flames point back to where it came from. On the sheet they point up.
            Roll = way.LengthSquared() > 0 ? Mathf.Atan2(way.X, -way.Y) : 0,
            Age = projectile.Progress
        });
    }
}
