using System;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>A sister built of rigid parts on joints, with a painted face. Twelve poses a second.</summary>
public sealed partial class SisterRig : SisterModel
{
    /// <summary>The hem follows the upper body a little.</summary>
    private const float HemFollows = 0.35f;
    private static readonly StringName DrawingParameter = "drawing";
    private static readonly Vector3 KneesPoint = new(0.12f, 0, 1);
    private static readonly Vector3 ElbowsPoint = new(0.65f, -0.75f, -0.35f);

    private readonly Node3D _hips = new() { Name = "Hips" };
    private readonly Node3D _torso = new() { Name = "Torso" };
    private readonly Node3D _head = new() { Name = "Head" };
    private readonly PaintedPart _skirt;
    private readonly Side[] _sides = new Side[2];
    private readonly ShaderMaterial _face = PaintMaterials.Make("face");
    private SisterMood _mood;
    private SisterPose _pose;
    private SisterPose _before;
    private double _seconds;
    private long _drawing = -1;

    public SisterRig(SisterId id) : base(id)
    {
        Name = id.ToString();
        AddChild(_hips);
        _hips.AddChild(_torso);
        _torso.AddChild(_head);
        _torso.AddChild(Weapon);
        _head.Position = Build.Neck.ToGodot();
        if (id == SisterId.Tansy)
        {
            Part(nameof(SisterSketches.TansyTorso), SisterSketches.TansyTorso, _torso);
            _skirt = Part(nameof(SisterSketches.TansySkirt), SisterSketches.TansySkirt, _hips);
            Part(nameof(SisterSketches.TansySatchel), SisterSketches.TansySatchel, _skirt, 0.33f, -0.1f, 0.02f).RotationDegrees = new Vector3(0, 0, 14);
            Part(nameof(SisterSketches.TansyHead), SisterSketches.TansyHead, _head);
            Part(nameof(SisterSketches.TansyColander), SisterSketches.TansyColander, _head, 0, 0.245f, 0.01f).RotationDegrees = new Vector3(-7, 0, -6);
        }
        else
        {
            Part(nameof(SisterSketches.OdaTorso), SisterSketches.OdaTorso, _torso);
            _skirt = Part(nameof(SisterSketches.OdaSkirt), SisterSketches.OdaSkirt, _hips);
            Part(nameof(SisterSketches.OdaHead), SisterSketches.OdaHead, _head);
        }

        for (var index = 0; index < _sides.Length; index++)
        {
            _sides[index] = id == SisterId.Tansy
                ? new Side(
                    index == 0 ? 1 : -1, Part(nameof(SisterSketches.TansyUpperArm), SisterSketches.TansyUpperArm, _torso), Part(nameof(SisterSketches.TansyForearm), SisterSketches.TansyForearm, _torso),
                    Part(nameof(SisterSketches.TansyHand), SisterSketches.TansyHand, _torso), Part(nameof(SisterSketches.TansyThigh), SisterSketches.TansyThigh, this),
                    Part(nameof(SisterSketches.TansyShin), SisterSketches.TansyShin, this), Part(nameof(SisterSketches.TansyFoot), SisterSketches.TansyFoot, this))
                : new Side(
                    index == 0 ? 1 : -1, Part(nameof(SisterSketches.OdaUpperArm), SisterSketches.OdaUpperArm, _torso), Part(nameof(SisterSketches.OdaForearm), SisterSketches.OdaForearm, _torso),
                    Part(nameof(SisterSketches.OdaHand), SisterSketches.OdaHand, _torso), Part(nameof(SisterSketches.OdaThigh), SisterSketches.OdaThigh, this),
                    Part(nameof(SisterSketches.OdaShin), SisterSketches.OdaShin, this), Part(nameof(SisterSketches.OdaFoot), SisterSketches.OdaFoot, this));
        }

        _face.SetShaderParameter("sheet", PaintMaterials.Picture(id == SisterId.Tansy ? "characters/tansy/face_tansy.png" : "characters/oda/face_oda.png"));
        _head.AddChild(new MeshInstance3D { Name = "Face", Mesh = FacePatch.Build(id), MaterialOverride = _face });
        _pose = SisterPoses.Of(id, SisterMood.Idle, 0);
        Apply(_pose);
    }

    public override void Show(SisterMood mood, double seconds)
    {
        var drawing = (long)(seconds * DrawingClock.PerSecond + 1e-6);
        if (mood == _mood && drawing == _drawing)
        {
            return;
        }

        if (mood != _mood || seconds < _seconds)
        {
            _before = _pose;
        }

        (_mood, _drawing, _seconds) = (mood, drawing, seconds);
        _pose = SisterPoses.Of(Id, mood, seconds, _before);
        Apply(_pose);
    }

    private static PaintedPart Part(string shape, Func<MeshSketch> sketch, Node3D joint, float x = 0, float y = 0, float z = 0) =>
        PaintedPart.Of(shape, sketch, PaintMaterials.Figure(Line)).On(joint, x, y, z);

    private void Apply(in SisterPose pose)
    {
        _hips.Position = new Vector3(0, Build.HipHeight - pose.Crouch, 0);
        _torso.RotationDegrees = new Vector3(pose.Lean, pose.Turn, pose.Roll);
        _skirt.RotationDegrees = new Vector3(pose.Lean * HemFollows - pose.Sway, pose.Turn * HemFollows, pose.Roll * HemFollows);
        _head.RotationDegrees = new Vector3(pose.Nod, pose.HeadTurn, pose.HeadRoll);
        Weapon.Position = pose.Weapon.ToGodot();
        Weapon.RotationDegrees = pose.WeaponTurn.ToGodot();
        _face.SetShaderParameter(DrawingParameter, (int)pose.Face);
        var left = pose.FreeHand.ToGodot().Lerp(Weapon.Transform * Build.LeftGrip.ToGodot(), pose.Hold);
        Reach(_sides[0], left, pose.LeftFoot.ToGodot());
        Reach(_sides[1], Weapon.Transform * Build.RightGrip.ToGodot(), pose.RightFoot.ToGodot());
    }

    private void Reach(Side side, Vector3 hand, Vector3 foot)
    {
        var shoulder = Mirror(Build.Shoulder.ToGodot(), side.Sign);
        var elbow = Limb.Joint(shoulder.ToNumerics(), hand.ToNumerics(), Build.UpperArm, Build.Forearm, Mirror(ElbowsPoint, side.Sign).ToNumerics()).ToGodot();
        side.UpperArm.Transform = Between(shoulder, elbow, Build.UpperArm);
        side.Forearm.Transform = Between(elbow, hand, Build.Forearm);
        side.Hand.Transform = new Transform3D(side.Forearm.Basis.Orthonormalized(), hand);

        var hip = _hips.Position + new Vector3(Build.HipSide * side.Sign, 0, 0);
        var ankle = Mirror(foot, side.Sign) + new Vector3(0, Build.Ankle, 0);
        var knee = Limb.Joint(hip.ToNumerics(), ankle.ToNumerics(), Build.Thigh, Build.Shin, Mirror(KneesPoint, side.Sign).ToNumerics()).ToGodot();
        side.Thigh.Transform = Between(hip, knee, Build.Thigh);
        side.Shin.Transform = Between(knee, ankle, Build.Shin);
        side.Foot.Transform = new Transform3D(Basis.FromEuler(new Vector3(0, Mathf.DegToRad(14 * side.Sign), 0)), ankle);
    }

    private static Vector3 Mirror(Vector3 place, int sign) => new(place.X * sign, place.Y, place.Z);

    /// <summary>Hangs a limb between two joints. Its sketch hangs down from the first one.</summary>
    private static Transform3D Between(Vector3 from, Vector3 to, float length)
    {
        var way = from - to;
        var up = way.Normalized();
        var side = up.Cross(Mathf.Abs(up.Z) < 0.95f ? Vector3.Back : Vector3.Up).Normalized();
        return new Transform3D(new Basis(side, up * (way.Length() / length), side.Cross(up)), from);
    }

    /// <param name="Sign">1 for her left side, −1 for the right one.</param>
    private sealed record Side(int Sign, PaintedPart UpperArm, PaintedPart Forearm, PaintedPart Hand, PaintedPart Thigh, PaintedPart Shin, PaintedPart Foot);
}
