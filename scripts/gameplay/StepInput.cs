namespace NeonSisters.Gameplay;

/// <summary>
/// Carries the player's input from drawn frames to simulation steps. A press lasts one frame, but a fast screen draws
/// frames without a step and a slow one runs several steps per frame. Here every press reaches exactly one step.
/// </summary>
public sealed class StepInput
{
    private AimRay _aim;
    private bool _attackPressed;
    private bool _attackHeld;
    private bool _guardHeld;
    private bool _specialPressed;

    /// <summary>Call once per drawn frame, also when no step follows.</summary>
    public void AddFrame(AimRay aim, bool attackPressed, bool attackHeld, bool guardHeld, bool specialPressed)
    {
        _aim = aim;
        _attackPressed |= attackPressed;
        _attackHeld = attackHeld;
        _guardHeld = guardHeld;
        _specialPressed |= specialPressed;
    }

    /// <summary>The input for one simulation step.</summary>
    public BattleInput Take()
    {
        var input = new BattleInput(_aim, _attackHeld || _attackPressed, _guardHeld, _specialPressed);
        _attackPressed = false;
        _specialPressed = false;
        return input;
    }

    public void Clear()
    {
        _attackPressed = false;
        _specialPressed = false;
    }
}
