using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>One slot of the enemy pool. Positions are in metres from the camera stop: x right, y up, -z away from the camera.</summary>
public sealed class Enemy
{
    internal Enemy(int slot) => Slot = slot;

    public int Slot { get; }

    /// <summary>Goes up with every spawn, so a view notices when a slot is used again.</summary>
    public int Generation { get; internal set; }
    public EnemyStats Stats { get; internal set; } = EnemyStats.Clatterpail;
    public EnemyKind Kind => Stats.Kind;
    public EnemyState State { get; private set; } = EnemyState.Inactive;
    public bool IsActive => State != EnemyState.Inactive;

    /// <summary>Takes part in the fight: attacks and can be hit.</summary>
    public bool IsFighting => State is not (EnemyState.Inactive or EnemyState.Retreat);

    /// <summary>Centre of the body.</summary>
    public Vector3 Position { get; internal set; }

    /// <summary>The centre one step earlier, for smooth pictures between two steps.</summary>
    public Vector3 PreviousPosition { get; internal set; }
    public float Distance => -Position.Z;
    public int Lane { get; internal set; }
    public float Health { get; internal set; }
    public float Armour { get; internal set; }

    /// <summary>Hops or steps taken so far. The fraction says where in a hop it is.</summary>
    public float Strides { get; internal set; }

    /// <summary>Seconds in the current state.</summary>
    public double StateSeconds { get; internal set; }

    /// <summary>0 to 1 while it announces an attack, otherwise 0.</summary>
    public double TelegraphProgress => State == EnemyState.Telegraph ? Math.Min(1, StateSeconds / Stats.TelegraphSeconds) : 0;
    public double SecondsSinceHit { get; internal set; }
    internal float WeavePhase { get; set; }

    /// <summary>Where it is on its way to <see cref="Lane"/>: 2.5 is in the middle between lanes 2 and 3.</summary>
    internal float LanePlace { get; set; }

    /// <summary>Height of its centre while it stands or hovers.</summary>
    internal float Height { get; set; }

    /// <summary>Where it stops to attack, in metres in front of the camera.</summary>
    internal float StopDistance { get; set; }

    /// <summary>How long it still stands still.</summary>
    internal double StunLeft { get; set; }

    /// <summary>How far it still slides back, in metres.</summary>
    internal float PushLeft { get; set; }

    internal void Enter(EnemyState state)
    {
        State = state;
        StateSeconds = 0;
    }
}
