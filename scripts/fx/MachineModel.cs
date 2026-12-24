using System;
using System.Collections.Generic;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>A machine of the Night Shift, built of parts. The origin is the centre that can be hit.</summary>
public abstract partial class MachineModel : Node3D
{
    private static readonly Color Alarm = new("ff4f3e");
    private readonly List<PaintedPart> _parts = [];
    private readonly Node3D _root = new() { Name = "Root" };

    /// <param name="feet">Metres from the centre down to the ground: it leans and squashes from there.</param>
    /// <param name="seed">Every machine has its own strokes.</param>
    protected MachineModel(float feet, float seed)
    {
        Feet = feet;
        Seed = seed;
        _root.Position = new Vector3(0, -feet, 0);
        AddChild(_root);
        Body = new Node3D { Name = "Body", Position = new Vector3(0, feet, 0) };
        _root.AddChild(Body);
    }

    protected float Feet { get; }
    protected float Seed { get; }

    /// <summary>Joint for everything but feet that stay on the ground. Its origin is the centre again.</summary>
    protected Node3D Body { get; }

    /// <summary>Red eyes, seen from afar.</summary>
    public static Material AlarmEyes => PaintMaterials.Neon(new Color("ff7a5c"), Alarm, 1.15f);

    public static MachineModel Of(EnemyKind kind, float seed) => kind switch
    {
        EnemyKind.Clatterpail => new PailModel(seed),
        EnemyKind.Lamplugger => new LampModel(seed),
        EnemyKind.Carboy => new CarboyModel(seed),
        EnemyKind.Boilerback => new BoilerModel(seed),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown enemy.")
    };

    public bool IsFlashing
    {
        set
        {
            foreach (var part in _parts)
            {
                part.IsFlashing = value;
            }
        }
    }

    public void Show(Enemy enemy)
    {
        var pose = MachinePose.Of(enemy.State, enemy.StateSeconds, enemy.TelegraphProgress, enemy.SecondsSinceHit, enemy.Strides);
        _root.RotationDegrees = new Vector3(pose.Lean, pose.IsTurned ? 180 : 0, pose.Roll);
        _root.Position = new Vector3(0, -Feet, pose.Lunge);
        var breadth = 1 / Mathf.Sqrt(pose.Squash);
        _root.Scale = new Vector3(breadth, pose.Squash, breadth);
        Pose(enemy, pose);
    }

    /// <summary>Moves the limbs.</summary>
    protected abstract void Pose(Enemy enemy, in MachinePose pose);

    protected PaintedPart Add(string shape, Func<MeshSketch> sketch, Material material, Node3D? joint = null, float x = 0, float y = 0, float z = 0)
    {
        var part = PaintedPart.Of(shape, sketch, material, Seed).On(joint ?? Body, x, y, z);
        _parts.Add(part);
        return part;
    }
}
