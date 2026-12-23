using System;

namespace NeonSisters.Gestures;

/// <summary>
/// Turns a stream of recognised gestures into game actions with press edges.
/// PROVISIONAL mapping until docs/GESTURES.md decides the final set:
/// Closed_Fist = shoot (on entering the fist), Open_Palm = shield (while held), Victory = special (on entering).
/// </summary>
public sealed class GestureActionMapper
{
    private GestureKind _previous = GestureKind.None;

    public GestureActionMapper(float minimumScore = 0.6f)
    {
        if (!(minimumScore >= 0f) || !(minimumScore <= 1f))
        {
            throw new ArgumentOutOfRangeException(nameof(minimumScore), "Must be in [0, 1].");
        }

        MinimumScore = minimumScore;
    }

    public float MinimumScore { get; }
    public GestureKind Current { get; private set; } = GestureKind.None;
    public bool ShootPressed { get; private set; }
    public bool ShieldHeld { get; private set; }
    public bool SpecialPressed { get; private set; }

    /// <summary>Call once per NEW sidecar packet. Low-confidence gestures count as <see cref="GestureKind.None"/>.</summary>
    public void Update(GestureKind gesture, float score)
    {
        Current = score >= MinimumScore ? gesture : GestureKind.None;
        ShootPressed = Current == GestureKind.ClosedFist && _previous != GestureKind.ClosedFist;
        SpecialPressed = Current == GestureKind.Victory && _previous != GestureKind.Victory;
        ShieldHeld = Current == GestureKind.OpenPalm;
        _previous = Current;
    }

    /// <summary>Clears one-frame press flags on frames without a new packet. Held state is kept.</summary>
    public void ClearPresses()
    {
        ShootPressed = false;
        SpecialPressed = false;
    }

    public void Reset()
    {
        _previous = GestureKind.None;
        Current = GestureKind.None;
        ShootPressed = false;
        SpecialPressed = false;
        ShieldHeld = false;
    }
}
