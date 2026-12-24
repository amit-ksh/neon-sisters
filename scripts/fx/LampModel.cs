using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>The lamplugger: a street lamp that floats and throws slag with a ladle.</summary>
public sealed partial class LampModel : MachineModel
{
    private const float FeetMetres = 0.8f;

    private readonly PaintedPart _eyes;
    private readonly PaintedPart _arm;

    public LampModel(float seed) : base(FeetMetres, seed)
    {
        Add(nameof(MachineSketches.LampGlass), MachineSketches.LampGlass, PaintMaterials.Neon(new Color("fff1cf"), new Color("ffb45e"), 1.25f, line: 5));
        Add(nameof(MachineSketches.LampHood), MachineSketches.LampHood, PaintMaterials.Figure());
        _eyes = Add(nameof(MachineSketches.LampEyes), MachineSketches.LampEyes, PaintMaterials.Figure(0));
        _arm = Add(nameof(MachineSketches.LampArm), MachineSketches.LampArm, PaintMaterials.Figure(), null, 0.42f, 0.16f);
    }

    protected override void Pose(Enemy enemy, in MachinePose pose)
    {
        _eyes.MaterialOverride = pose.IsAlert ? AlarmEyes : PaintMaterials.Figure(0);
        // Back over the shoulder, then forward in one go.
        _arm.RotationDegrees = new Vector3(pose.Swing >= 0 ? 165 * pose.Swing : 95 * pose.Swing, 0, pose.Swing > 0 ? 24 * pose.Swing : 0);
    }
}
