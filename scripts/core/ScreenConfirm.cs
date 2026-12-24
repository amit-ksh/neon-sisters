namespace NeonSisters.Core;

/// <summary>
/// "Yes" on a screen: a held fist, a click or Enter. Neither may be left over from the screen before. The hand must have
/// been open for a moment (<see cref="HoldToConfirm"/>), and the button must have been left alone for one, so somebody who
/// still clicks after the fight does not click through the menus.
/// </summary>
public sealed class ScreenConfirm
{
    /// <summary>Nothing may be clicked on a new screen for this long before a click counts.</summary>
    public const double QuietSeconds = 0.5;

    private readonly HoldToConfirm _hold;
    private double _quietFor;

    public ScreenConfirm(double holdSeconds = HoldToConfirm.DefaultHoldSeconds) => _hold = new HoldToConfirm(holdSeconds);

    /// <summary>0 to 1: how full the ring is.</summary>
    public double Progress => _hold.Progress;

    /// <summary>Clicks count from now on.</summary>
    public bool AcceptsClicks => _quietFor >= QuietSeconds;

    /// <summary>Call every frame. Returns true once, when the target is confirmed.</summary>
    /// <param name="deltaSeconds">Time since the last call.</param>
    /// <param name="target">What the player points at, or <see cref="HoldToConfirm.NoTarget"/>.</param>
    /// <param name="hand">Null while no hand is seen, otherwise whether it is a fist.</param>
    /// <param name="isClicked">A click or Enter in this frame.</param>
    /// <param name="isAccepted">The screen can be confirmed already. Before that, only an open hand and a quiet button count.</param>
    public bool Step(double deltaSeconds, int target, bool? hand, bool isClicked, bool isAccepted = true)
    {
        var isFull = _hold.Step(deltaSeconds, target, isAccepted && hand == true, hand == false);
        if (AcceptsClicks)
        {
            return isFull || (isAccepted && isClicked && target != HoldToConfirm.NoTarget);
        }

        _quietFor = isClicked ? 0 : _quietFor + deltaSeconds;
        return isFull;
    }

    /// <summary>Call when a screen opens.</summary>
    public void Reset()
    {
        _hold.Reset();
        _quietFor = 0;
    }
}
