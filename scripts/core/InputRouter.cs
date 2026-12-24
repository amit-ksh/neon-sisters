using System;
using Godot;
using NeonSisters.Gestures;

namespace NeonSisters.Core;

/// <summary>
/// Autoload "Router". The ONLY place gameplay and menus read input from.
/// The hand drives it while one is visible; real mouse or key use takes over for a moment.
/// Rules and numbers: docs/GESTURES.md.
/// </summary>
public partial class InputRouter : Node
{
    // Kept in fields because a string literal in Input.IsAction...() allocates on every call.
    private static readonly StringName ShootAction = "shoot";
    private static readonly StringName ShieldAction = "shield";
    private static readonly StringName SpecialAction = "special";
    private static readonly StringName ConfirmAction = "confirm";
    private static readonly Vector2 Centre = new(0.5f, 0.5f);

    private readonly MouseActivity _mouse = new();
    private readonly HandPipeline _hand = new();
    private readonly InputArbiter _arbiter = new(HandPipeline.HandLostSeconds);
    private GestureClient? _gestures;

    /// <summary>Only for cameras that already send a mirrored picture; the tracker mirrors it once itself.</summary>
    [Export] public bool MirrorX { get; set; }

    public event Action<InputSource>? SourceChanged;

    public InputSource Source => _arbiter.Source;

    /// <summary>Crosshair position in viewport pixels.</summary>
    public Vector2 AimPoint { get; private set; }

    /// <summary>Crosshair position as 0..1 of the visible area.</summary>
    public Vector2 AimNormalized { get; private set; } = Centre;

    /// <summary>True for one frame when the attack starts.</summary>
    public bool ShootPressed { get; private set; }
    public bool ShootHeld { get; private set; }
    public bool ShieldHeld { get; private set; }

    /// <summary>True for one frame when the special is triggered.</summary>
    public bool SpecialPressed { get; private set; }

    /// <summary>True for one frame on a click or Enter: chooses at once in menus. The hand fills a ring with <see cref="ShootHeld"/>.</summary>
    public bool ConfirmPressed { get; private set; }

    /// <summary>False once the hand is lost, or after a long time without mouse or key use.</summary>
    public bool PlayerPresent => _arbiter.IsPresent;

    /// <summary>0 while the player is there, otherwise how long they have been gone. Stands still while the tracker is down.</summary>
    public double SecondsSincePresence => _arbiter.AbsentSeconds;

    /// <summary>The hand is in charge, but no packet has arrived for a second: trouble with the tracker, not a missing player.</summary>
    public bool TrackerDown => _arbiter.TrackerDown;

    /// <summary>The hand tracker is sending packets, whether it sees a hand or not.</summary>
    public bool HasTracker => (_gestures?.SecondsSincePacket ?? double.PositiveInfinity) < InputArbiter.TrackerDownSeconds;

    /// <summary>Position, size and shape of the player's hand. For calibration and for starting a visit only.</summary>
    public HandReading Reading => _hand.Reading;

    /// <summary>The reading has changed since the last frame. For starting a visit only.</summary>
    public bool IsReadingNew => _hand.IsReadingNew;

    /// <summary>The hand with the aim came up since <see cref="LooksForPalm"/> was set.</summary>
    public bool CameUpWhileLooking => _hand.CameUpWhileLooking;

    /// <summary>Index of the player's hand in the newest packet, or -1. For the debug overlay.</summary>
    public int SelectedHand => _hand.SelectedHand;

    public ActiveZone Zone => _hand.Zone;

    public GestureKind CurrentGesture => _hand.Gesture;

    public override void _Ready()
    {
        ProcessPriority = -100;
        ProcessMode = ProcessModeEnum.Always;
        AimPoint = GetViewport().GetVisibleRect().Size / 2f;
        _gestures = GetNodeOrNull<GestureClient>("/root/Gestures");
        if (_gestures != null)
        {
            _gestures.FrameReceived += OnFrameReceived;
        }
    }

    public override void _ExitTree()
    {
        if (_gestures != null)
        {
            _gestures.FrameReceived -= OnFrameReceived;
        }
    }

    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventMouseMotion motion:
                _mouse.AddMotion(motion.Relative.Length());
                break;
            case InputEventMouseButton:
            case InputEventKey { Echo: false } key when IsGameKey(key):
                _mouse.AddPress();
                break;
        }
    }

    public override void _Process(double delta)
    {
        _hand.Step(delta);
        if (Input.IsActionPressed(ShootAction) || Input.IsActionPressed(ShieldAction))
        {
            _mouse.AddPress();
        }

        var packetAge = _gestures?.SecondsSincePacket ?? double.PositiveInfinity;
        var sourceChanged = _arbiter.Update(_hand.Reading.IsTracked, _mouse.Consume(delta), packetAge, delta);
        if (Source == InputSource.Mouse)
        {
            PublishMouse();
        }
        else
        {
            PublishHand();
        }

        ConfirmPressed = (Source == InputSource.Mouse && ShootPressed) || Input.IsActionJustPressed(ConfirmAction);
        _hand.ClearPresses();
        if (sourceChanged)
        {
            SourceChanged?.Invoke(Source);
        }
    }

    /// <summary>Fits the aim to this player and ignores much smaller hands behind them.</summary>
    public void ApplyCalibration(ActiveZone zone, float handSize) => _hand.ApplyCalibration(zone, handSize);

    /// <summary>Forgets the player, for the next one.</summary>
    public void ResetCalibration() => _hand.ResetCalibration();

    /// <summary>Set while the attract screen waits for a raised palm: such a palm then comes before all other hands.</summary>
    public bool LooksForPalm
    {
        get => _hand.LooksForPalm;
        set => _hand.LooksForPalm = value;
    }

    private void PublishMouse()
    {
        var size = GetViewport().GetVisibleRect().Size;
        AimPoint = GetViewport().GetMousePosition();
        AimNormalized = size is { X: > 0, Y: > 0 } ? (AimPoint / size).Clamp(Vector2.Zero, Vector2.One) : Centre;
        ShootPressed = Input.IsActionJustPressed(ShootAction);
        ShootHeld = Input.IsActionPressed(ShootAction);
        ShieldHeld = Input.IsActionPressed(ShieldAction);
        SpecialPressed = Input.IsActionJustPressed(SpecialAction);
    }

    private void PublishHand()
    {
        AimNormalized = new Vector2((float)_hand.AimX, (float)_hand.AimY);
        AimPoint = AimNormalized * GetViewport().GetVisibleRect().Size;
        ShootPressed = _hand.ShootPressed;
        ShootHeld = _hand.ShootHeld;
        ShieldHeld = _hand.ShieldHeld;
        SpecialPressed = _hand.SpecialPressed;
    }

    /// <summary>Staff keys must not take the aim away from the hand.</summary>
    private static bool IsGameKey(InputEventKey key) => key.IsAction(SpecialAction) || key.IsAction(ConfirmAction);

    private void OnFrameReceived(HandFrame frame)
    {
        _hand.MirrorX = MirrorX;
        _hand.AddPacket(frame);
    }
}
