using Godot;

namespace NeonSisters.UI;

/// <summary>Covers the picture while the player is missing: "show your open hand", and a ring that runs empty.</summary>
public partial class LostHandScreen : Control
{
    private const float RingRadius = 150f;
    private const float RingWidth = 18f;

    private static readonly Color Lime = new("b7f03a");
    private static readonly Color Ink = new("14101a");

    private double _patience;

    public void ShowPatience(bool isMissing, double patienceLeft)
    {
        Visible = isMissing;
        if (isMissing && !Mathf.IsEqualApprox(_patience, patienceLeft))
        {
            _patience = patienceLeft;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var centre = new Vector2(Size.X / 2, Size.Y * 0.62f);
        DrawArc(centre, RingRadius, 0, Mathf.Tau, 64, Ink, RingWidth + 8, true);
        var top = -Mathf.Pi / 2;
        DrawArc(centre, RingRadius, top, top + Mathf.Tau * (float)_patience, 64, Lime, RingWidth, true);
    }
}
