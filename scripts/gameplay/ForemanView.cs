using Godot;

namespace NeonSisters.Gameplay;

/// <summary>
/// Simple picture of the boss until build step 11: a furnace with a clock face, a door and two crane arms. What can be
/// hit is as big as it looks.
/// </summary>
public partial class ForemanView : Node3D
{
    private const double FlashSeconds = 0.08;
    private const float RingStart = 3f;
    private const float RingEnd = 1.25f;
    private const float RestingSide = 3f;
    private const float RestingUp = 1.2f;
    private const float RisesFrom = -6f;

    private static readonly Color Iron = new("4a4f57");
    private static readonly Color Rust = new("7a4a35");
    private static readonly Color Cream = new("f3e6c8");
    private static readonly Color Glow = new("ff9a3c");
    private static readonly Color Alarm = new("ff4f3e");

    private readonly StandardMaterial3D _iron = Matte(Iron);
    private readonly StandardMaterial3D _knuckle = Matte(Rust);
    private readonly StandardMaterial3D _glowing = Unlit(Glow);
    private readonly MeshInstance3D[] _arms = new MeshInstance3D[2];
    private readonly MeshInstance3D _ring = new();
    private MeshInstance3D? _body;
    private MeshInstance3D? _face;
    private MeshInstance3D? _door;
    private MeshInstance3D? _furnace;

    public override void _Ready()
    {
        _body = Part(new CylinderMesh { TopRadius = 1.5f, BottomRadius = 2f, Height = 5.6f, RadialSegments = 20 }, _iron);
        _face = Part(new SphereMesh { Radius = Foreman.RadiusOf(ForemanPart.Face), Height = 0.5f }, Unlit(Cream));
        _face.RotationDegrees = new Vector3(90, 0, 0);
        _door = Part(new BoxMesh { Size = new Vector3(1.7f, 1.7f, 0.25f) }, Matte(Rust));
        _furnace = Part(new BoxMesh { Size = new Vector3(1.6f, 1.6f, 0.2f) }, Unlit(Glow));
        for (var arm = 0; arm < _arms.Length; arm++)
        {
            _arms[arm] = Part(new SphereMesh { Radius = Foreman.RadiusOf(ForemanPart.Knuckle), Height = 2 * Foreman.RadiusOf(ForemanPart.Knuckle) }, _knuckle);
        }

        _ring.Mesh = new TorusMesh { InnerRadius = 0.92f, OuterRadius = 1f };
        var alarm = Unlit(Alarm);
        alarm.NoDepthTest = true;
        _ring.MaterialOverride = alarm;
        _ring.RotationDegrees = new Vector3(90, 0, 0);
        AddChild(_ring);
        Hide();
    }

    public void Show(Foreman foreman)
    {
        Visible = foreman.State is not (ForemanState.Away or ForemanState.Down);
        if (!Visible)
        {
            return;
        }

        var arrival = foreman.State == ForemanState.Arriving ? (float)(foreman.StateSeconds / Foreman.ArrivalSeconds) : 1f;
        Position = new Vector3(0, Mathf.Lerp(RisesFrom, 0, arrival), 0);
        var body = foreman.PlaceOf(ForemanPart.Body).ToGodot();
        _body!.Position = body + new Vector3(0, -0.2f, -1.2f);
        _face!.Position = foreman.PlaceOf(ForemanPart.Face).ToGodot() + new Vector3(0, 0, 0.5f);
        var door = foreman.PlaceOf(ForemanPart.Door).ToGodot();
        _furnace!.Position = door + new Vector3(0, 0, 0.5f);
        // Closed, open with its armour hanging half in front, or gone.
        _door!.Visible = !foreman.IsDoorOpen || foreman.DoorArmour > 0;
        _door.Position = door + new Vector3(foreman.IsDoorOpen ? 0.7f : 0, 0, 0.7f);
        ShowArms(foreman, body);
        ShowRing(foreman);
        _iron.AlbedoColor = foreman.SecondsSinceHit < FlashSeconds ? Cream : Iron;
    }

    private void ShowArms(Foreman foreman, Vector3 body)
    {
        for (var arm = 0; arm < _arms.Length; arm++)
        {
            var isLeft = arm == 0;
            var isSlamming = foreman.IsAnnouncingSlam && foreman.Attack == (isLeft ? ForemanAttack.LeftSlam : ForemanAttack.RightSlam);
            // The slamming fist stays where it can be hit until the last moment.
            _arms[arm].Position = isSlamming
                ? foreman.PlaceOf(ForemanPart.Knuckle).ToGodot()
                : new Vector3(body.X + (isLeft ? -RestingSide : RestingSide), foreman.State == ForemanState.Stunned ? 0.6f : RestingUp, body.Z);
            _arms[arm].MaterialOverride = isSlamming ? _glowing : _knuckle;
        }
    }

    private void ShowRing(Foreman foreman)
    {
        _ring.Visible = foreman.State == ForemanState.Announcing;
        if (!_ring.Visible)
        {
            return;
        }

        var part = foreman.IsAnnouncingSlam ? ForemanPart.Knuckle : ForemanPart.Door;
        _ring.Position = foreman.PlaceOf(part).ToGodot() + new Vector3(0, 0, 0.9f);
        _ring.Scale = Vector3.One * (Foreman.RadiusOf(part) * Mathf.Lerp(RingStart, RingEnd, (float)foreman.AnnounceProgress));
    }

    private MeshInstance3D Part(Mesh mesh, Material material)
    {
        var part = new MeshInstance3D { Mesh = mesh, MaterialOverride = material };
        AddChild(part);
        return part;
    }

    private static StandardMaterial3D Matte(Color color) => new() { AlbedoColor = color, Roughness = 0.9f };

    private static StandardMaterial3D Unlit(Color color) =>
        new() { AlbedoColor = color, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded };
}
