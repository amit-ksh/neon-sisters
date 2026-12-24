using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>The two sisters side by side. The one the player points at stands out.</summary>
public partial class SelectScreen : Control
{
    private static readonly Color Bright = new(1, 1, 1);
    private static readonly Color Dim = new(1, 1, 1, 0.45f);

    private Control? _tansy;
    private Control? _oda;

    public override void _Ready()
    {
        _tansy = GetNode<Control>("%TansyHalf");
        _oda = GetNode<Control>("%OdaHalf");
    }

    public void ShowChoice(SisterId? chosen)
    {
        _tansy!.Modulate = chosen == SisterId.Tansy ? Bright : Dim;
        _oda!.Modulate = chosen == SisterId.Oda ? Bright : Dim;
    }
}
