using Godot;
using NeonSisters.Core;
using NeonSisters.Gestures;

namespace NeonSisters.UI;

/// <summary>F1 overlay: input source, fps, gesture, packet rate and the tracked hand landmarks.</summary>
public partial class DebugOverlay : Control
{
    private const double TextRefreshSeconds = 0.25;

    private GestureClient? _gestures;
    private InputRouter? _router;
    private Label? _label;
    private double _sinceRefresh = TextRefreshSeconds;

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        _gestures = GetNodeOrNull<GestureClient>("/root/Gestures");
        _router = GetNodeOrNull<InputRouter>("/root/Router");
        _label = GetNodeOrNull<Label>("%DebugLabel");
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("debug_toggle"))
        {
            Visible = !Visible;
            GetViewport().SetInputAsHandled();
        }
    }

    public override void _Process(double delta)
    {
        if (!Visible)
        {
            return;
        }

        QueueRedraw();
        _sinceRefresh += delta;
        if (_sinceRefresh < TextRefreshSeconds || _label == null)
        {
            return;
        }

        _sinceRefresh = 0;
        var hand = _gestures?.PrimaryHand;
        _label.Text =
            $"source: {_router?.Source}   fps: {Engine.GetFramesPerSecond()}\n" +
            $"udp: {(_gestures?.IsListening == true ? "listening" : "OFF")}   packets/s: {_gestures?.PacketsPerSecond}   sidecar: {(_gestures?.SidecarStarted == true ? "auto-started" : "manual")}\n" +
            $"hands: {_gestures?.Frame.HandCount}   gesture: {hand?.Gesture} ({hand?.Score:0.00})   mapped: {_router?.CurrentGesture}\n" +
            $"shoot: {_router?.ShootPressed}   shield: {_router?.ShieldHeld}   special: {_router?.SpecialPressed}";
    }

    public override void _Draw()
    {
        if (_gestures is not { HasHand: true })
        {
            return;
        }

        var size = GetViewportRect().Size;
        var frame = _gestures.Frame;
        for (var h = 0; h < frame.HandCount; h++)
        {
            var hand = frame.Hands[h];
            for (var i = 0; i < hand.ValidLandmarks; i++)
            {
                var point = new Vector2(hand.X(i) * size.X, hand.Y(i) * size.Y) - GlobalPosition;
                DrawCircle(point, i == GestureMath.MiddleKnuckle ? 9f : 6f, i == GestureMath.MiddleKnuckle ? Colors.Yellow : new Color(1f, 0.3f, 0.85f));
            }
        }
    }
}
