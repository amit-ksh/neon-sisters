using Godot;

namespace NeonSisters.Gameplay;

/// <summary>Simple picture of one enemy slot until build step 11: a tin can, and a red ring that closes before an attack.</summary>
public partial class EnemyView : Node3D
{
    private const double FlashSeconds = 0.08;
    private const float RingStart = 3f;

    /// <summary>It closes to just outside the body, where it can still be seen.</summary>
    private const float RingEnd = 1.25f;

    private static readonly Color Tin = new("8d8478");
    private static readonly Color Flash = new("f3e6c8");
    private static readonly Color Alarm = new("ff4f3e");

    private readonly StandardMaterial3D _tin = new() { AlbedoColor = Tin, Roughness = 0.9f };
    private readonly MeshInstance3D _body = new();
    private readonly MeshInstance3D _ring = new();

    public override void _Ready()
    {
        _body.Mesh = new CylinderMesh { TopRadius = 0.36f, BottomRadius = 0.32f, Height = 0.62f, RadialSegments = 12 };
        _body.MaterialOverride = _tin;
        _ring.Mesh = new TorusMesh { InnerRadius = 0.9f, OuterRadius = 1f };
        _ring.MaterialOverride = new StandardMaterial3D { AlbedoColor = Alarm, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = true };
        _ring.RotationDegrees = new Vector3(90, 0, 0);
        AddChild(_body);
        AddChild(_ring);
        Hide();
    }

    /// <summary>Copies the slot into the picture. <paramref name="blend"/> is the way from the last step to the next.</summary>
    public void Show(Enemy enemy, float blend)
    {
        Visible = enemy.IsActive;
        if (!enemy.IsActive)
        {
            return;
        }

        Position = enemy.PreviousPosition.ToGodot().Lerp(enemy.Position.ToGodot(), blend);
        _tin.AlbedoColor = enemy.SecondsSinceHit < FlashSeconds ? Flash : Tin;
        _ring.Visible = enemy.State == EnemyState.Telegraph;
        _ring.Scale = Vector3.One * (enemy.Stats.Radius * Mathf.Lerp(RingStart, RingEnd, (float)enemy.TelegraphProgress));
    }
}
