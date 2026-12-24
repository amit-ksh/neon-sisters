using System;
using Godot;
using NeonSisters.Audio;
using NeonSisters.Core;
using NeonSisters.Gestures;

namespace NeonSisters.UI;

/// <summary>F1 overlay for staff: input source, fps, tracker state, all visible hands (the player's in lime) and the aim zone.</summary>
public partial class DebugOverlay : Control
{
    private const double TextRefreshSeconds = 0.25;
    private const double SilentSeconds = 1.0;

    private static readonly Color PlayerColor = new("b7f03a");
    private static readonly Color OtherColor = new("f3e6c8");
    private static readonly Color ZoneColor = new("8fe3c7");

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
        _label.Text =
            $"source: {_router?.Source}   fps: {Engine.GetFramesPerSecond()}   shape: {_router?.CurrentGesture}\n" +
            $"tracker: {TrackerState()}   packets/s: {_gestures?.PacketsPerSecond}   hands: {_gestures?.Frame.HandCount}   hand size: {_router?.Reading.Size:0.000}\n" +
            $"shoot: {_router?.ShootHeld}   shield: {_router?.ShieldHeld}   away for: {Math.Min(_router?.SecondsSincePresence ?? 0, 99):0.0} s   sound: {(AudioDirector.IsMuted ? "OFF (M)" : "on (M)")}\n" +
            (_gestures is { IsRateLow: true } ? "LOW LIGHT / LOW FPS: more light from the front" : "");
    }

    private string TrackerState()
    {
        if (_gestures is not { IsListening: true })
        {
            return "OFF (port busy)";
        }

        if (_gestures.SecondsSincePacket > SilentSeconds)
        {
            return _gestures.OwnTrackerRunning ? "starting" : "not running";
        }

        return _gestures.OwnTrackerRunning ? "running" : "started by hand";
    }

    public override void _Draw()
    {
        if (_gestures == null || _router == null || _gestures.SecondsSincePacket > SilentSeconds)
        {
            return;
        }

        var size = GetViewportRect().Size;
        var zone = _router.Zone;
        var corner = new Vector2((float)(zone.CenterX - zone.Width / 2), (float)(zone.CenterY - zone.Height / 2)) * size;
        DrawRect(new Rect2(corner - GlobalPosition, new Vector2((float)zone.Width, (float)zone.Height) * size), ZoneColor, false, 3f);
        var frame = _gestures.Frame;
        for (var h = 0; h < frame.HandCount; h++)
        {
            var hand = frame.Hands[h];
            var color = h == _router.SelectedHand ? PlayerColor : OtherColor;
            for (var i = 0; i < hand.ValidLandmarks; i++)
            {
                var point = new Vector2(hand.X(i), hand.Y(i)) * size - GlobalPosition;
                DrawCircle(point, i == GestureMath.MiddleKnuckle ? 9f : 6f, color);
            }
        }
    }
}
