using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>One slot of the pool of slag lumps that fly through the air (docs/GDD.md section 7).</summary>
public sealed class Projectile
{
    private Vector3 _from;
    private Vector3 _to;
    private Vector3 _arch;
    private double _flightSeconds;
    private double _seconds;

    internal Projectile(int slot) => Slot = slot;

    public int Slot { get; }

    /// <summary>Goes up with every launch, so a view notices when a slot is used again.</summary>
    public int Generation { get; private set; }
    public ProjectileState State { get; private set; } = ProjectileState.Inactive;
    public bool IsActive => State != ProjectileState.Inactive;

    /// <summary>On its way to the sister: can be shot down.</summary>
    public bool IsIncoming => State == ProjectileState.Incoming;
    public Vector3 Position { get; private set; }

    /// <summary>The place one step earlier, for smooth pictures between two steps.</summary>
    public Vector3 PreviousPosition { get; private set; }

    /// <summary>The fight is over and it hangs in the air.</summary>
    internal void Settle() => PreviousPosition = Position;

    /// <summary>Where this flight began.</summary>
    internal Vector3 From => _from;

    /// <summary>0 to 1: the way it has flown.</summary>
    public double Progress => Math.Clamp(_seconds / _flightSeconds, 0, 1);
    public double SecondsLeft => _flightSeconds - _seconds;

    /// <summary>Who threw it.</summary>
    internal int OwnerSlot { get; private set; }
    internal int OwnerGeneration { get; private set; }

    /// <param name="ownerSlot">Slot of the one who throws it.</param>
    /// <param name="ownerGeneration">Generation of that slot.</param>
    /// <param name="from">Where it starts.</param>
    /// <param name="to">Where it lands.</param>
    /// <param name="arch">How far it is off the straight line halfway.</param>
    /// <param name="flightSeconds">How long it flies.</param>
    internal void Launch(int ownerSlot, int ownerGeneration, Vector3 from, Vector3 to, Vector3 arch, double flightSeconds)
    {
        Generation++;
        OwnerSlot = ownerSlot;
        OwnerGeneration = ownerGeneration;
        Fly(ProjectileState.Incoming, from, to, arch, flightSeconds);
        PreviousPosition = Position;
    }

    internal void SendBack(Vector3 to, Vector3 arch, double flightSeconds) =>
        Fly(ProjectileState.Returning, Position, to, arch, flightSeconds);

    internal void Remove() => State = ProjectileState.Inactive;

    /// <summary>Returns true when it arrives.</summary>
    internal bool Step(double deltaSeconds)
    {
        _seconds += deltaSeconds;
        PreviousPosition = Position;
        var way = (float)Progress;
        Position = Vector3.Lerp(_from, _to, way) + _arch * (4f * way * (1f - way));
        return Progress >= 1;
    }

    private void Fly(ProjectileState state, Vector3 from, Vector3 to, Vector3 arch, double flightSeconds)
    {
        State = state;
        Position = from;
        _from = from;
        _to = to;
        _arch = arch;
        _flightSeconds = flightSeconds;
        _seconds = 0;
    }
}
