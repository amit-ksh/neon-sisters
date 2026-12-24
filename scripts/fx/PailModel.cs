using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>The clatterpail: a lunch pail that hops on three springs.</summary>
public sealed partial class PailModel : MachineModel
{
    private const int LegCount = 3;
    private const float FeetMetres = 0.45f;
    private const float LegMetres = 0.27f;

    private readonly Node3D[] _legs = new Node3D[LegCount];
    private readonly PaintedPart _lid;
    private readonly PaintedPart _handle;
    private readonly PaintedPart _eyes;

    public PailModel(float seed) : base(FeetMetres, seed)
    {
        var paint = PaintMaterials.Figure();
        Add(nameof(MachineSketches.PailBody), MachineSketches.PailBody, paint);
        _lid = Add(nameof(MachineSketches.PailLid), MachineSketches.PailLid, paint, null, 0, 0.25f, -0.38f);
        _handle = Add(nameof(MachineSketches.PailHandle), MachineSketches.PailHandle, paint, null, 0, 0.12f);
        _eyes = Add(nameof(MachineSketches.PailEyes), MachineSketches.PailEyes, PaintMaterials.Figure(0));
        Add(nameof(MachineSketches.PailPupils), MachineSketches.PailPupils, PaintMaterials.Figure(0));
        for (var leg = 0; leg < LegCount; leg++)
        {
            var angle = Mathf.Tau * (leg + 0.25f) / LegCount;
            _legs[leg] = Add(nameof(MachineSketches.Spring), MachineSketches.Spring, PaintMaterials.Figure(4), null, Mathf.Cos(angle) * 0.2f, -0.18f, Mathf.Sin(angle) * 0.2f);
        }
    }

    protected override void Pose(Enemy enemy, in MachinePose pose)
    {
        _lid.RotationDegrees = new Vector3(-75 * pose.Open, 0, 0);
        _handle.RotationDegrees = new Vector3(pose.IsAlert ? -60 : 62 - 30 * pose.Air, 0, 0);
        _eyes.MaterialOverride = pose.IsAlert ? AlarmEyes : PaintMaterials.Figure(0);
        for (var leg = 0; leg < LegCount; leg++)
        {
            // Squeezed on the ground, long in the air, and one after the other.
            _legs[leg].Scale = new Vector3(1, LegMetres * (1 + 0.55f * pose.Air), 1);
            _legs[leg].RotationDegrees = new Vector3(pose.Air * (leg - 1) * 14, 0, 0);
        }
    }
}
