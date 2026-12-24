using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>The carboy: a bottle of glowing chemical on a runaway trolley. Shooting it is a good idea.</summary>
public sealed partial class CarboyModel : MachineModel
{
    private const int WheelCount = 4;
    private const float FeetMetres = 0.70f;
    private const float WheelRadius = 0.19f;

    private readonly PaintedPart[] _wheels = new PaintedPart[WheelCount];
    private readonly PaintedPart _cork;

    public CarboyModel(float seed) : base(FeetMetres, seed)
    {
        var paint = PaintMaterials.Figure();
        Add(nameof(MachineSketches.CarboyGlass), MachineSketches.CarboyGlass, PaintMaterials.Neon(new Color("f4ffd0"), new Color("b7f03a"), 1.1f, 0.12f, 0, 6));
        Add(nameof(MachineSketches.CarboyBasket), MachineSketches.CarboyBasket, paint);
        Add(nameof(MachineSketches.CarboyTrolley), MachineSketches.CarboyTrolley, paint);
        _cork = Add(nameof(MachineSketches.CarboyCork), MachineSketches.CarboyCork, paint);
        for (var wheel = 0; wheel < WheelCount; wheel++)
        {
            _wheels[wheel] = Add(
                nameof(MachineSketches.CarboyWheel), MachineSketches.CarboyWheel, paint, null,
                wheel % 2 == 0 ? -0.46f : 0.46f, WheelRadius - FeetMetres, wheel < 2 ? 0.32f : -0.3f);
        }
    }

    protected override void Pose(Enemy enemy, in MachinePose pose)
    {
        var turn = Mathf.RadToDeg(enemy.Strides * enemy.Stats.StrideMetres / WheelRadius);
        foreach (var wheel in _wheels)
        {
            // Where the spokes were in the last drawing does not matter, so they may turn with every frame.
            wheel.RotationDegrees = new Vector3(turn, 0, 0);
        }

        _cork.Position = new Vector3(0, 0.62f + 0.5f * pose.Open, 0);
        _cork.RotationDegrees = new Vector3(0, 0, 50 * pose.Open);
    }
}
