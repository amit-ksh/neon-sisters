namespace NeonSisters.Gestures;

/// <summary>
/// Everything between a tracker packet and the game: whose hand it is, its shape, the actions and the aim
/// (docs/GESTURES.md section 3). Free of Godot, so recordings can be played through it in unit tests.
/// Per rendered frame: <see cref="AddPacket"/> for each new packet, then <see cref="Step"/>, then read the
/// properties, then <see cref="ClearPresses"/>.
/// </summary>
public sealed class HandPipeline
{
    public const double HandLostSeconds = 0.25;
    public const double SpecialHoldSeconds = 0.25;
    public const double SpecialRearmSeconds = 0.15;
    public const double AimMinCutoffHz = 1.0;
    public const double AimBeta = 2.0;

    /// <summary>Size of a hand 1.4 m from the camera, a little further away than a player's at the floor mark.</summary>
    public const float TypicalHandSize = 0.08f;

    private readonly PacketClock _clock = new();
    private readonly PrimaryHandSelector _selector = new();
    private readonly GestureStabilizer _stabilizer = new();
    private readonly GestureActionMapper _mapper = new(0f, SpecialHoldSeconds, SpecialRearmSeconds);
    private readonly AimSmoother _smoother = new(AimMinCutoffHz, AimBeta);
    private readonly AimFollower _follower = new();
    private readonly ZoneFollower _zone = new(ActiveZone.InTheMiddle(TypicalHandSize));
    private bool _isCalibrated;
    private bool _seenSinceStep;
    private double _unseenFor;

    /// <summary>The hand with the aim, not debounced. For calibration and for starting a visit.</summary>
    public HandReading Reading { get; private set; }

    /// <summary>The reading is from a picture that has come since the last <see cref="Step"/>.</summary>
    public bool IsReadingNew { get; private set; }

    /// <summary>The hand with the aim came up since <see cref="LooksForPalm"/> was set.</summary>
    public bool CameUpWhileLooking => _selector.CameUpWhileLooking;

    /// <summary>Index of the hand with the aim in the newest packet, or <see cref="PrimaryHandSelector.NoHand"/>.</summary>
    public int SelectedHand { get; private set; } = PrimaryHandSelector.NoHand;

    public ActiveZone Zone => _zone.Zone;

    /// <summary>Set while the attract screen waits for a raised palm: such a palm then comes before all other hands.</summary>
    public bool LooksForPalm
    {
        get => _selector.LooksForPalm;
        set => _selector.LooksForPalm = value;
    }

    /// <summary>For cameras that already send a mirrored picture.</summary>
    public bool MirrorX { get; set; }

    public GestureKind Gesture => _mapper.Current;

    /// <summary>Crosshair position, 0..1 across the screen.</summary>
    public double AimX => _follower.X;
    public double AimY => _follower.Y;

    /// <summary>An attack started since the last <see cref="ClearPresses"/>.</summary>
    public bool ShootPressed { get; private set; }
    public bool ShootHeld => _mapper.ShootHeld;

    /// <summary>Open palm, or no hand at all: a player whose hand was lost cannot defend, so the guard is free.</summary>
    public bool ShieldHeld => _mapper.ShieldHeld || !Reading.IsTracked;

    /// <summary>A special was triggered since the last <see cref="ClearPresses"/>.</summary>
    public bool SpecialPressed { get; private set; }

    public void AddPacket(HandFrame frame)
    {
        if (MirrorX)
        {
            frame.MirrorX();
        }

        var seconds = _clock.Advance(frame.TimestampMs);
        SelectedHand = _selector.Select(frame, _zone.PlayersZone, seconds);
        if (SelectedHand == PrimaryHandSelector.NoHand)
        {
            return;
        }

        Reading = HandReading.Of(frame.Hands[SelectedHand], _selector.IsLowered);
        _seenSinceStep = true;
        if (_selector.FollowedChanged)
        {
            StartWithNewHand();
        }

        UpdateActions(seconds);
        _zone.Update(Reading, _selector.FollowsPlayer, seconds);
        UpdateAim(seconds);
    }

    /// <summary>Call once per rendered frame, after the new packets.</summary>
    public void Step(double deltaSeconds)
    {
        _unseenFor = _seenSinceStep ? 0 : _unseenFor + deltaSeconds;
        IsReadingNew = _seenSinceStep;
        _seenSinceStep = false;
        if (Reading.IsTracked && _unseenFor > HandLostSeconds)
        {
            Reading = default;
            SelectedHand = PrimaryHandSelector.NoHand;
            _zone.Release();
            ForgetHand();
        }

        _follower.Step(deltaSeconds);
    }

    public void ClearPresses()
    {
        ShootPressed = false;
        SpecialPressed = false;
    }

    /// <summary>
    /// Fits the aim to this player and makes the hand that is followed now the player's. While a hand only fills in, the
    /// calibration from before stays.
    /// </summary>
    public void ApplyCalibration(ActiveZone zone, float handSize)
    {
        if (!_selector.MayCalibrate)
        {
            return;
        }

        _isCalibrated = true;
        _selector.Calibrate(handSize);
        _zone.Place(zone);
        _smoother.Reset();
    }

    /// <summary>Forgets the player, for the next one.</summary>
    public void ResetCalibration()
    {
        _isCalibrated = false;
        _selector.ForgetPlayer();
        _zone.Place(ActiveZone.InTheMiddle(Reading.IsTracked ? Reading.Size : TypicalHandSize));
        _smoother.Reset();
    }

    private void StartWithNewHand()
    {
        ForgetHand();
        if (!_isCalibrated)
        {
            _zone.Place(ActiveZone.InTheMiddle(Reading.Size));
        }

        _zone.Start(_selector.FollowedUpSince);
    }

    private void ForgetHand()
    {
        _stabilizer.Reset();
        _mapper.Reset();
        _smoother.Reset();
        _follower.Reset();
    }

    private void UpdateActions(double seconds)
    {
        // The timers of the special count only while its shape is really shown, not while the debounce covers for it.
        var shape = _stabilizer.Update(Reading.Shape, seconds);
        _mapper.Update(shape, 1f, _stabilizer.StableSeenAt, _stabilizer.StableSince);
        ShootPressed |= _mapper.ShootPressed;
        SpecialPressed |= _mapper.SpecialPressed;
    }

    private void UpdateAim(double seconds)
    {
        var (x, y) = Zone.Map(Reading.X, Reading.Y);
        (x, y) = _smoother.Update(x, y, seconds);
        _follower.SetTarget(x, y);
    }
}
