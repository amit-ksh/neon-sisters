using System;

namespace NeonSisters.Gestures;

/// <summary>
/// Turns a stream of gestures into game actions with press edges (docs/GESTURES.md):
/// Closed_Fist = attack (edge and hold), Open_Palm = guard (while held), Victory = special (once per hold).
/// </summary>
public sealed class GestureActionMapper
{
    private const double TimeTolerance = 1e-6;

    private readonly double _specialHoldSeconds;
    private readonly double _specialRearmSeconds;
    private GestureKind _previous = GestureKind.None;
    private double _currentSince;
    private bool _isFirstUpdate = true;
    private bool _specialArmed = true;

    /// <param name="minimumScore">Gestures below this score count as none.</param>
    /// <param name="specialHoldSeconds">How long Victory must be shown before the special fires.</param>
    /// <param name="specialRearmSeconds">How long another shape must be shown before Victory can fire again.</param>
    public GestureActionMapper(float minimumScore = 0.6f, double specialHoldSeconds = 0, double specialRearmSeconds = 0)
    {
        if (!(minimumScore >= 0f) || !(minimumScore <= 1f))
        {
            throw new ArgumentOutOfRangeException(nameof(minimumScore), "Must be in [0, 1].");
        }

        MinimumScore = minimumScore;
        _specialHoldSeconds = specialHoldSeconds;
        _specialRearmSeconds = specialRearmSeconds;
    }

    public float MinimumScore { get; }
    public GestureKind Current { get; private set; } = GestureKind.None;
    public bool ShootPressed { get; private set; }
    public bool ShootHeld { get; private set; }
    public bool ShieldHeld { get; private set; }
    public bool SpecialPressed { get; private set; }

    /// <summary>Call once per NEW sidecar packet. Low-confidence gestures count as <see cref="GestureKind.None"/>.</summary>
    /// <param name="gesture">The shape that counts now.</param>
    /// <param name="score">How sure the reader is, 0..1.</param>
    /// <param name="seconds">Packet time, or when the shape was last really shown while a debounce covers a flicker.</param>
    /// <param name="shownSince">When the shape was first shown, if a debounce made it count later than that.</param>
    public void Update(GestureKind gesture, float score, double seconds = 0, double? shownSince = null)
    {
        Current = score >= MinimumScore ? gesture : GestureKind.None;
        if (Current != _previous || _isFirstUpdate)
        {
            _currentSince = shownSince ?? seconds;
            _isFirstUpdate = false;
        }

        var heldFor = seconds - _currentSince + TimeTolerance;
        ShootHeld = Current == GestureKind.ClosedFist;
        ShootPressed = ShootHeld && _previous != GestureKind.ClosedFist;
        ShieldHeld = Current == GestureKind.OpenPalm;

        SpecialPressed = false;
        if (Current == GestureKind.Victory)
        {
            if (_specialArmed && heldFor >= _specialHoldSeconds)
            {
                SpecialPressed = true;
                _specialArmed = false;
            }
        }
        else if (heldFor >= _specialRearmSeconds)
        {
            _specialArmed = true;
        }

        _previous = Current;
    }

    /// <summary>Clears one-frame press flags on frames without a new packet. Held state is kept.</summary>
    public void ClearPresses()
    {
        ShootPressed = false;
        SpecialPressed = false;
    }

    /// <summary>
    /// Forgets the hand and starts all timers again. A special that already fired still needs another shape
    /// before it fires again.
    /// </summary>
    public void Reset()
    {
        _previous = GestureKind.None;
        _isFirstUpdate = true;
        Current = GestureKind.None;
        ShootPressed = false;
        ShootHeld = false;
        SpecialPressed = false;
        ShieldHeld = false;
    }
}
