using System;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>
/// A sister from assets/characters/&lt;id&gt;/&lt;id&gt;.glb: painted with our strokes, moved by its own clips in twelve
/// drawings a second, and with the built weapon in its hand. The contract is in docs/CHARACTERS.md.
/// </summary>
public sealed partial class SculptedSister : SisterModel
{
    private const string IdleClip = "idle";
    private static readonly string[] Joints = ["weapon", "RightHand"];
    private readonly AnimationPlayer? _player;
    private readonly Node3D _hand;
    private readonly string?[] _clips = new string?[Enum.GetValues<SisterMood>().Length];
    private SisterMood? _mood;
    private long _drawing = -1;

    private SculptedSister(SisterId id, Node3D scene) : base(id)
    {
        AddChild(scene);
        foreach (var node in scene.FindChildren("*", nameof(MeshInstance3D), true, false))
        {
            Paint((MeshInstance3D)node);
        }

        _player = scene.FindChildren("*", nameof(AnimationPlayer), true, false) is [AnimationPlayer player, ..] ? player : null;
        if (_player != null)
        {
            _player.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
            // Asking for the list makes garbage, so it is asked for once.
            var names = _player.GetAnimationList();
            foreach (var mood in Enum.GetValues<SisterMood>())
            {
                _clips[(int)mood] = ClipFor(mood, names);
            }
        }

        // Her hand is at the grip, not in the middle of the weapon.
        Weapon.Position = -Build.RightGrip.ToGodot();
        _hand = WeaponJoint(scene) ?? this;
        _hand.AddChild(Weapon);
    }

    public static SculptedSister? Load(SisterId id)
    {
        var name = id == SisterId.Tansy ? "tansy" : "oda";
        var path = $"res://assets/characters/{name}/{name}.glb";
        return ResourceLoader.Exists(path) && GD.Load<PackedScene>(path)?.Instantiate() is Node3D scene ? new SculptedSister(id, scene) : null;
    }

    public override void Show(SisterMood mood, double seconds)
    {
        HoldWeapon();
        var drawing = (long)(seconds * DrawingClock.PerSecond);
        if (_player == null || mood == _mood && drawing == _drawing)
        {
            return;
        }

        (_mood, _drawing) = (mood, drawing);
        var clip = _clips[(int)mood];
        if (clip == null)
        {
            return;
        }

        _player.CurrentAnimation = clip;
        var length = Math.Max(_player.CurrentAnimationLength, 1 / DrawingClock.PerSecond);
        var place = drawing / DrawingClock.PerSecond;
        _player.Seek(IsEndless(mood) ? place % length : Math.Min(place, length), true);
    }

    /// <summary>Many programs export a skeleton in centimetres. The weapon stays as big as it is.</summary>
    private void HoldWeapon()
    {
        var size = _hand.GlobalBasis.Scale / GlobalBasis.Scale;
        if (!size.IsEqualApprox(Vector3.One / Weapon.Scale) && !Mathf.IsZeroApprox(size.X * size.Y * size.Z))
        {
            Weapon.Scale = Vector3.One / size;
            Weapon.Position = -Build.RightGrip.ToGodot() / size;
        }
    }

    private static bool IsEndless(SisterMood mood) => mood is not (SisterMood.Hurt or SisterMood.Special or SisterMood.Defeat);

    /// <summary>The clip of a mood, or the idle one, or none.</summary>
    private static string? ClipFor(SisterMood mood, string[] clips)
    {
        var wanted = mood == SisterMood.Chosen ? "cheer" : mood.ToString().ToLowerInvariant();
        return Find(wanted) ?? Find(IdleClip);

        string? Find(string name) => Array.Find(clips, clip => string.Equals(clip, name, StringComparison.OrdinalIgnoreCase));
    }

    private static void Paint(MeshInstance3D part)
    {
        for (var surface = 0; surface < part.Mesh.GetSurfaceCount(); surface++)
        {
            var own = part.GetActiveMaterial(surface) as BaseMaterial3D;
            part.SetSurfaceOverrideMaterial(surface, PaintMaterials.Sculpted(own?.AlbedoTexture, own?.AlbedoColor ?? Colors.White));
        }
    }

    private static Node3D? WeaponJoint(Node3D scene)
    {
        foreach (var name in Joints)
        {
            if (scene.FindChild(name, true, false) is Node3D node)
            {
                return node;
            }

            foreach (var found in scene.FindChildren("*", nameof(Skeleton3D), true, false))
            {
                var skeleton = (Skeleton3D)found;
                for (var bone = 0; bone < skeleton.GetBoneCount(); bone++)
                {
                    // Mixamo puts its own name in front.
                    if (skeleton.GetBoneName(bone).EndsWith(name, StringComparison.OrdinalIgnoreCase))
                    {
                        var hand = new BoneAttachment3D { Name = "WeaponHand", BoneName = skeleton.GetBoneName(bone) };
                        skeleton.AddChild(hand);
                        return hand;
                    }
                }
            }
        }

        return null;
    }
}
