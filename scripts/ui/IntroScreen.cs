using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>The name of the chosen sister while the street opens up.</summary>
public partial class IntroScreen : Control
{
    private Label? _name;

    public override void _Ready() => _name = GetNode<Label>("%SisterName");

    public void ShowSister(SisterId sister) => _name!.Text = sister == SisterId.Tansy ? "TANSY QUILL" : "ODA QUILL";
}
