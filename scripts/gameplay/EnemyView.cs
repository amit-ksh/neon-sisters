using System;
using System.Collections.Generic;
using Godot;

namespace NeonSisters.Gameplay;

/// <summary>
/// Simple picture of one enemy slot until build step 11: a few basic shapes per machine, and a red ring that closes
/// before an attack.
/// </summary>
public partial class EnemyView : Node3D
{
    private const double FlashSeconds = 0.08;
    private const float RingStart = 3f;

    /// <summary>It closes to just outside the body, where it can still be seen.</summary>
    private const float RingEnd = 1.25f;

    private const float OwnLight = 0.45f;
    private static readonly Color Flash = new("f3e6c8");
    private static readonly Color Alarm = new("ff4f3e");
    private static readonly Color Tin = new("8d8478");
    private static readonly Color Brass = new("b98a3c");
    private static readonly Color Amber = new("ffb45e");
    private static readonly Color Lime = new("b7f03a");
    private static readonly Color Iron = new("4a4f57");
    private static readonly Color Door = new("7a4a35");

    private readonly Node3D[] _pictures = new Node3D[Enum.GetValues<EnemyKind>().Length];
    private readonly List<MeshInstance3D> _parts = [];
    private readonly StandardMaterial3D _flash = Unlit(Flash);
    private readonly MeshInstance3D _ring = new();
    private MeshInstance3D? _armour;
    private bool _isFlashing;

    public override void _Ready()
    {
        AddPicture(
            EnemyKind.Clatterpail,
            Part(new CylinderMesh { TopRadius = 0.36f, BottomRadius = 0.32f, Height = 0.62f, RadialSegments = 12 }, Matte(Tin)));
        AddPicture(
            EnemyKind.Lamplugger,
            Part(new CylinderMesh { TopRadius = 0.08f, BottomRadius = 0.42f, Height = 0.35f, RadialSegments = 12 }, Matte(Brass), 0.3f),
            Part(new SphereMesh { Radius = 0.26f, Height = 0.52f }, Unlit(Amber)));
        AddPicture(
            EnemyKind.Carboy,
            Part(new SphereMesh { Radius = 0.45f, Height = 0.9f }, Unlit(Lime)),
            Part(new CylinderMesh { TopRadius = 0.12f, BottomRadius = 0.16f, Height = 0.35f, RadialSegments = 12 }, Matte(Brass), 0.55f),
            Part(new BoxMesh { Size = new Vector3(0.9f, 0.12f, 0.7f) }, Matte(Iron), -0.5f));
        _armour = Part(new BoxMesh { Size = new Vector3(0.95f, 1.1f, 0.14f) }, Matte(Door));
        _armour.Position = new Vector3(0, 0, 0.88f);
        AddPicture(
            EnemyKind.Boilerback,
            Part(new CylinderMesh { TopRadius = 0.75f, BottomRadius = 0.9f, Height = 1.9f, RadialSegments = 16 }, Matte(Iron)),
            Part(new SphereMesh { Radius = 0.35f, Height = 0.7f }, Unlit(Amber), 0, 0.6f),
            _armour);
        _ring.Mesh = new TorusMesh { InnerRadius = 0.92f, OuterRadius = 1f };
        var alarm = Unlit(Alarm);
        alarm.NoDepthTest = true;
        _ring.MaterialOverride = alarm;
        _ring.RotationDegrees = new Vector3(90, 0, 0);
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
        for (var kind = 0; kind < _pictures.Length; kind++)
        {
            _pictures[kind].Visible = kind == (int)enemy.Kind;
        }

        _armour!.Visible = enemy.Armour > 0;
        ShowFlash(enemy.SecondsSinceHit < FlashSeconds);
        _ring.Visible = enemy.State == EnemyState.Telegraph;
        _ring.Scale = Vector3.One * (enemy.Stats.Radius * Mathf.Lerp(RingStart, RingEnd, (float)enemy.TelegraphProgress));
    }

    private void ShowFlash(bool isFlashing)
    {
        if (isFlashing == _isFlashing)
        {
            return;
        }

        _isFlashing = isFlashing;
        foreach (var part in _parts)
        {
            part.MaterialOverlay = isFlashing ? _flash : null;
        }
    }

    private void AddPicture(EnemyKind kind, params MeshInstance3D[] parts)
    {
        var picture = new Node3D { Name = kind.ToString() };
        foreach (var part in parts)
        {
            picture.AddChild(part);
            _parts.Add(part);
        }

        _pictures[(int)kind] = picture;
        AddChild(picture);
    }

    private static MeshInstance3D Part(Mesh mesh, Material material, float up = 0, float front = 0) =>
        new() { Mesh = mesh, MaterialOverride = material, Position = new Vector3(0, up, front) };

    /// <summary>A little light of its own, so that nobody gets lost in the shade of a street.</summary>
    private static StandardMaterial3D Matte(Color color) =>
        new() { AlbedoColor = color, Roughness = 0.9f, EmissionEnabled = true, Emission = color, EmissionEnergyMultiplier = OwnLight };

    private static StandardMaterial3D Unlit(Color color) =>
        new() { AlbedoColor = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
}
