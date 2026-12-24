using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>A sister with her weapon, feet at the origin, looking along +z.</summary>
public abstract partial class SisterModel : Node3D
{
    protected SisterModel(SisterId id)
    {
        Id = id;
        Build = SisterBuild.For(id);
        Weapon = PaintedPart.Of(
            id == SisterId.Tansy ? nameof(SisterSketches.Kettle) : nameof(SisterSketches.Bellringer),
            id == SisterId.Tansy ? SisterSketches.Kettle : SisterSketches.Bellringer, PaintMaterials.Figure(Line));
        Muzzle = new Node3D { Name = "Muzzle", Position = Build.Muzzle.ToGodot() };
        Weapon.AddChild(Muzzle);
    }

    /// <summary>Width of her ink line.</summary>
    protected const float Line = 5.5f;

    public SisterId Id { get; }

    /// <summary>Where rivets and rings leave the weapon.</summary>
    public Node3D Muzzle { get; }
    protected SisterBuild Build { get; }
    protected PaintedPart Weapon { get; }

    /// <summary>The sculpted model if there is one (docs/CHARACTERS.md), otherwise the one built of parts.</summary>
    public static SisterModel Of(SisterId id) => SculptedSister.Load(id) ?? (SisterModel)new SisterRig(id);

    /// <param name="mood">What she does.</param>
    /// <param name="seconds">Since when.</param>
    public abstract void Show(SisterMood mood, double seconds);
}
