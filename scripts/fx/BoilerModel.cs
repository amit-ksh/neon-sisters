using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>The boilerback: a walking boiler with hammer arms, and a door for armour.</summary>
public sealed partial class BoilerModel : MachineModel
{
    private const float FeetMetres = 1.10f;

    private readonly PaintedPart _door;
    private readonly PaintedPart _eyes;
    private readonly PaintedPart[] _arms = new PaintedPart[2];
    private readonly PaintedPart[] _legs = new PaintedPart[2];

    public BoilerModel(float seed) : base(FeetMetres, seed)
    {
        var paint = PaintMaterials.Figure(8);
        Add(nameof(MachineSketches.BoilerBody), MachineSketches.BoilerBody, paint);
        Add(nameof(MachineSketches.BoilerFire), MachineSketches.BoilerFire, PaintMaterials.Neon(new Color("ffe0a0"), new Color("f0a038"), 1.2f, 0.1f));
        _eyes = Add(nameof(MachineSketches.BoilerEyes), MachineSketches.BoilerEyes, CalmEyes);
        _door = Add(nameof(MachineSketches.BoilerDoor), MachineSketches.BoilerDoor, paint, null, -0.55f, -0.12f, 0.95f);
        for (var side = 0; side < 2; side++)
        {
            var x = side == 0 ? -1f : 1f;
            _arms[side] = Add(nameof(MachineSketches.BoilerArm), MachineSketches.BoilerArm, paint, null, x * 1.02f, 0.3f);
            _legs[side] = Add(nameof(MachineSketches.BoilerLeg), MachineSketches.BoilerLeg, paint, null, x * 0.42f, -0.7f);
        }
    }

    private static Material CalmEyes => PaintMaterials.Neon(new Color("fff1cf"), new Color("ffb45e"), 1.2f);

    protected override void Pose(Enemy enemy, in MachinePose pose)
    {
        _door.Visible = enemy.Armour > 0;
        _door.RotationDegrees = new Vector3(0, enemy.SecondsSinceHit < 0.17 ? -14 : 0, 0);
        _eyes.MaterialOverride = pose.IsAlert ? AlarmEyes : CalmEyes;
        var step = enemy.State is EnemyState.Approach or EnemyState.Retreat ? Mathf.Sin(enemy.Strides * Mathf.Pi) : 0;
        for (var side = 0; side < 2; side++)
        {
            var way = side == 0 ? step : -step;
            // Both hammers go up over the head and come down together.
            _arms[side].RotationDegrees = new Vector3(pose.Swing >= 0 ? -165 * pose.Swing + 22 * way : 60 * pose.Swing, 0, 0);
            _legs[side].RotationDegrees = new Vector3(-24 * way, 0, 0);
        }
    }
}
