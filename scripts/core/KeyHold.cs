namespace NeonSisters.Core;

/// <summary>A key that acts only when it is held for a while, so no visitor does it by accident.</summary>
/// <param name="seconds">How long.</param>
public sealed class KeyHold(double seconds)
{
    private double _heldFor;

    /// <summary>Returns true once per hold.</summary>
    public bool Step(double deltaSeconds, bool isDown)
    {
        var before = _heldFor;
        _heldFor = isDown ? _heldFor + deltaSeconds : 0;
        return before < seconds && _heldFor >= seconds;
    }
}
