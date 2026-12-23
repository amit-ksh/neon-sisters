using System;
using Godot;
using NeonSisters.Gestures;

namespace NeonSisters.Core;

/// <summary>
/// Autoload "Router". The ONLY place gameplay reads aim/shoot/shield/special from.
/// Gestures drive it while a hand is visible; any mouse/keyboard use takes over for <see cref="MouseOverrideSeconds"/>.
/// </summary>
public partial class InputRouter : Node
{
    private readonly GestureActionMapper _mapper = new();
    private AimSmoother _smoother = new(1.0, 2.0);
    private GestureClient? _gestures;
    private bool _packetPending;
    private double _lastMouseUseAt = double.NegativeInfinity;

    [Export] public double MouseOverrideSeconds { get; set; } = 2.0;
    [Export(PropertyHint.Range, "0,0.45,0.01")] public double ActiveZoneMargin { get; set; } = 0.15;
    [Export] public bool MirrorX { get; set; }
    [Export(PropertyHint.Range, "0,20,1")] public int AimLandmark { get; set; } = GestureMath.MiddleKnuckle;
    [Export] public double AimMinCutoffHz { get; set; } = 1.0;
    [Export] public double AimBeta { get; set; } = 2.0;

    public event Action<InputSource>? SourceChanged;

    public InputSource Source { get; private set; } = InputSource.Mouse;
    public Vector2 AimPoint { get; private set; }
    public bool ShootPressed { get; private set; }
    public bool ShieldHeld { get; private set; }
    public bool SpecialPressed { get; private set; }
    public GestureKind CurrentGesture => _mapper.Current;

    public override void _Ready()
    {
        ProcessPriority = -100;
        _smoother = new AimSmoother(AimMinCutoffHz, AimBeta);
        AimPoint = GetViewport().GetVisibleRect().Size / 2f;
        _gestures = GetNodeOrNull<GestureClient>("/root/Gestures");
        if (_gestures != null)
        {
            _gestures.HandUpdated += OnHandUpdated;
            _gestures.HandLost += OnHandLost;
        }
    }

    public override void _ExitTree()
    {
        if (_gestures != null)
        {
            _gestures.HandUpdated -= OnHandUpdated;
            _gestures.HandLost -= OnHandLost;
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event is InputEventMouseMotion or InputEventMouseButton || @event is InputEventKey { Pressed: true, Echo: false })
        {
            _lastMouseUseAt = Time.GetTicksMsec() / 1000.0;
        }
    }

    public override void _Process(double delta)
    {
        var now = Time.GetTicksMsec() / 1000.0;
        var gestureAvailable = _gestures is { HasHand: true };
        var next = gestureAvailable && now - _lastMouseUseAt > MouseOverrideSeconds ? InputSource.Gesture : InputSource.Mouse;
        if (next != Source)
        {
            Source = next;
            _smoother.Reset();
            _mapper.Reset();
            SourceChanged?.Invoke(Source);
        }

        if (Source == InputSource.Mouse)
        {
            AimPoint = GetViewport().GetMousePosition();
            ShootPressed = Input.IsActionJustPressed("shoot");
            ShieldHeld = Input.IsActionPressed("shield");
            SpecialPressed = Input.IsActionJustPressed("special");
            _packetPending = false;
            return;
        }

        if (_packetPending && _gestures != null)
        {
            _packetPending = false;
            var hand = _gestures.PrimaryHand;
            _mapper.Update(hand.Gesture, hand.Score);
            if (hand.ValidLandmarks > AimLandmark)
            {
                var (x, y) = GestureMath.CameraToScreen(hand.X(AimLandmark), hand.Y(AimLandmark), ActiveZoneMargin, MirrorX);
                var (sx, sy) = _smoother.Update(x, y, now);
                var size = GetViewport().GetVisibleRect().Size;
                AimPoint = new Vector2((float)(sx * size.X), (float)(sy * size.Y));
            }
        }
        else
        {
            _mapper.ClearPresses();
        }

        ShootPressed = _mapper.ShootPressed;
        ShieldHeld = _mapper.ShieldHeld;
        SpecialPressed = _mapper.SpecialPressed || Input.IsActionJustPressed("special");
    }

    private void OnHandUpdated() => _packetPending = true;

    private void OnHandLost() => _mapper.Reset();
}
