using System;
using System.Collections.Generic;
using Godot;
using NeonSisters.Fx;

namespace NeonSisters.Gameplay;

/// <summary>
/// The picture of the boss: a furnace with a cracked station clock for a head and two crane arms. What can be hit is where
/// it looks, and his clock shows how close he is to midnight.
/// </summary>
public partial class ForemanView : Node3D
{
    private const float RingStart = 3f;
    private const float RingEnd = 1.25f;
    private const float RisesFrom = -6f;

    /// <summary>His belly is this far behind the place where he stands, so that door, face and fists are at that place.</summary>
    private const float BodyBack = 1.6f;
    private const double FallSeconds = 0.9;

    /// <summary>He is big, so his strokes are big.</summary>
    private const float StrokeMetres = 3.4f;

    private static readonly Color Alarm = new("ff4f3e");
    private static readonly Color Amber = new("ffb45e");
    private static readonly Color Hot = new("ffe0a0");

    private readonly Node3D _root = new() { Name = "Root" };
    private readonly Node3D _torso = new() { Name = "Torso", Position = new Vector3(0, 0, -BodyBack) };
    private readonly Node3D _head = new() { Name = "Head" };
    private readonly Node3D[] _doors = new Node3D[2];
    private readonly Arm[] _arms = new Arm[2];
    private readonly List<PaintedPart> _flashing = [];
    private readonly HitFlash _flash = new();
    private readonly MeshInstance3D _ring = new();
    private PaintedPart? _eyes;
    private PaintedPart? _hour;
    private PaintedPart? _minute;
    private double _downFor;

    public override void _Ready()
    {
        AddChild(_root);
        _root.AddChild(_torso);
        _root.AddChild(_head);
        var paint = PaintMaterials.Figure(9, StrokeMetres);
        Part(nameof(MachineSketches.ForemanBody), MachineSketches.ForemanBody, paint, _torso);
        Part(nameof(MachineSketches.ForemanFire), MachineSketches.ForemanFire, PaintMaterials.Neon(Hot, new Color("f08a30"), 1.35f, 0.5f), _torso, 0, ForemanPose.FireHeight, ForemanPose.FireForward);
        for (var side = 0; side < _doors.Length; side++)
        {
            _doors[side] = new Node3D { Name = $"Door{side}", Position = new Vector3(side == 0 ? -1f : 1f, 2, 2.36f) };
            _torso.AddChild(_doors[side]);
        }

        // The second half is the first one, turned round its middle: a mirrored mesh would show its inside.
        Part(nameof(MachineSketches.ForemanDoor), MachineSketches.ForemanDoor, paint, _doors[0]);
        Part(nameof(MachineSketches.ForemanDoor), MachineSketches.ForemanDoor, paint, _doors[1]).RotationDegrees = new Vector3(0, 0, 180);
        _flashing.Add(Part(nameof(MachineSketches.ForemanHead), MachineSketches.ForemanHead, paint, _head));
        _eyes = Part(nameof(MachineSketches.ForemanEyes), MachineSketches.ForemanEyes, PaintMaterials.Figure(0), _head);
        _hour = Part("ForemanHour", static () => MachineSketches.ClockHand(0.42f, 0.09f), PaintMaterials.Figure(0), _head, 0, 0, 0.2f);
        _minute = Part("ForemanMinute", static () => MachineSketches.ClockHand(0.66f, 0.06f), PaintMaterials.Figure(0), _head, 0, 0, 0.23f);
        for (var side = 0; side < _arms.Length; side++)
        {
            _arms[side] = new Arm(
                Part(nameof(MachineSketches.CraneBeam), MachineSketches.CraneBeam, paint, _root),
                Part(nameof(MachineSketches.CraneBeam), MachineSketches.CraneBeam, paint, _root),
                Part(nameof(MachineSketches.ForemanFist), MachineSketches.ForemanFist, paint, _root));
            _flashing.Add(_arms[side].Fist);
        }

        _ring.Mesh = new TorusMesh { InnerRadius = 0.92f, OuterRadius = 1f };
        _ring.MaterialOverride = new StandardMaterial3D
        {
            AlbedoColor = Alarm, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, NoDepthTest = true
        };
        _ring.RotationDegrees = new Vector3(90, 0, 0);
        AddChild(_ring);
        Hide();
    }

    /// <param name="foreman">What he does.</param>
    /// <param name="deltaSeconds">Length of the frame.</param>
    public void Show(Foreman foreman, double deltaSeconds)
    {
        _downFor = foreman.State == ForemanState.Down ? _downFor + deltaSeconds : 0;
        Visible = foreman.State != ForemanState.Away;
        if (!Visible)
        {
            _flash.Reset();
            return;
        }

        var pose = ForemanPose.Of(foreman);
        var arrival = foreman.State == ForemanState.Arriving ? (float)(foreman.StateSeconds / Foreman.ArrivalSeconds) : 1f;
        var fall = (float)Math.Min(1, _downFor / FallSeconds);
        var face = foreman.PlaceOf(ForemanPart.Face).ToGodot();
        _root.Position = new Vector3(face.X, Mathf.Lerp(RisesFrom, 0, 1 - (1 - arrival) * (1 - arrival)) - 1.2f * fall * fall, face.Z);
        _root.RotationDegrees = new Vector3(-70 * fall * fall, 0, 0);
        // He ducks, so that his face stays in front of his shoulders and the fire where it can be hit.
        _torso.Position = new Vector3(0, pose.BodyHeight(foreman.PlaceOf(ForemanPart.Door).Y), -BodyBack);
        _torso.RotationDegrees = new Vector3(pose.Lean * ForemanPose.BellyShare, 0, pose.Roll);
        _head.Position = new Vector3(0, face.Y, 0.35f * foreman.Lean);
        _head.RotationDegrees = new Vector3(pose.Lean * 0.5f, 0, -pose.Roll * 1.6f);
        _doors[0].RotationDegrees = new Vector3(0, -118 * pose.Door, 0);
        _doors[1].RotationDegrees = new Vector3(0, 118 * pose.Door, 0);
        _doors[0].Visible = _doors[1].Visible = !foreman.IsDoorOpen || foreman.DoorArmour > 0;
        var alert = foreman.State is ForemanState.Announcing or ForemanState.Throwing;
        _eyes!.MaterialOverride = alert ? MachineModel.AlarmEyes : PaintMaterials.Figure(0);
        ShowClock(foreman);
        ShowArm(_arms[0], new Vector3(-2.15f, 3.35f, -BodyBack), pose.LeftFist.ToGodot(), IsKnuckle(foreman, ForemanAttack.LeftSlam));
        ShowArm(_arms[1], new Vector3(2.15f, 3.35f, -BodyBack), pose.RightFist.ToGodot(), IsKnuckle(foreman, ForemanAttack.RightSlam));
        ShowRing(foreman);
        var isFlashing = _flash.Step(deltaSeconds, foreman.SecondsSinceHit);
        foreach (var part in _flashing)
        {
            part.IsFlashing = isFlashing;
        }
    }

    private static bool IsKnuckle(Foreman foreman, ForemanAttack attack) => foreman.IsAnnouncingSlam && foreman.Attack == attack;

    /// <summary>The less health, the closer to twelve.</summary>
    private void ShowClock(Foreman foreman)
    {
        var late = 1 - Mathf.Clamp(foreman.Health / Foreman.MaximumHealth, 0, 1);
        _hour!.RotationDegrees = new Vector3(0, 0, 90 * (1 - late));
        _minute!.RotationDegrees = new Vector3(0, 0, foreman.State == ForemanState.Stunned ? -240 * (float)foreman.StateSeconds : 1080 * (1 - late));
    }

    private static void ShowArm(Arm arm, Vector3 shoulder, Vector3 fist, bool isGlowing)
    {
        var elbow = (shoulder + fist) / 2 + new Vector3(Mathf.Sign(shoulder.X) * 0.9f, 0.8f, -0.2f);
        Stretch(arm.Upper, shoulder, elbow);
        Stretch(arm.Lower, elbow, fist + new Vector3(0, 0.6f, 0));
        arm.Fist.Position = fist;
        arm.Fist.MaterialOverride = isGlowing ? PaintMaterials.Glowing(Amber, 1.1f) : PaintMaterials.Figure(9, StrokeMetres);
    }

    /// <summary>A crane pushes its beams out as far as it needs.</summary>
    private static void Stretch(Node3D beam, Vector3 from, Vector3 to)
    {
        var down = to - from;
        var length = down.Length();
        var y = -down / length;
        var x = y.Cross(Vector3.Back).Normalized();
        beam.Transform = new Transform3D(new Basis(x, y * length, x.Cross(y)), from);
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

    private static PaintedPart Part(string shape, Func<MeshSketch> sketch, Material material, Node3D joint, float x = 0, float y = 0, float z = 0) =>
        PaintedPart.Of(shape, sketch, material).On(joint, x, y, z);

    private readonly record struct Arm(PaintedPart Upper, PaintedPart Lower, PaintedPart Fist);
}
