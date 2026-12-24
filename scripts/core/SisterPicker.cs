using NeonSisters.Gameplay;

namespace NeonSisters.Core;

/// <summary>
/// Which sister the aim has chosen (docs/BOOTH.md section 4). A resting hand points at the middle, so the middle
/// chooses nobody, and a chosen sister stays until the aim is clearly on the other side.
/// </summary>
public sealed class SisterPicker
{
    /// <summary>How far past the middle the aim must be, as a share of the screen.</summary>
    public const double PastMiddle = 0.08;

    public SisterId? Chosen { get; private set; }

    /// <summary>Returns true when another sister was chosen.</summary>
    public bool Update(double aimX)
    {
        var before = Chosen;
        if (aimX < 0.5 - PastMiddle)
        {
            Chosen = SisterId.Tansy;
        }
        else if (aimX > 0.5 + PastMiddle)
        {
            Chosen = SisterId.Oda;
        }

        return Chosen != before;
    }

    public void Reset() => Chosen = null;

    /// <summary>Who plays when time is up: the one chosen last, or the one who played less today.</summary>
    public SisterId ChosenOr(int tansyPlays, int odaPlays) => Chosen ?? (odaPlays < tansyPlays ? SisterId.Oda : SisterId.Tansy);
}
