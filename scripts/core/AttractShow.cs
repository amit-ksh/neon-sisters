using NeonSisters.Gameplay;

namespace NeonSisters.Core;

/// <summary>
/// What plays behind the logo while nobody is there (docs/BOOTH.md section 2): short clips of the real game, the sisters
/// in turn, from another beat each time.
/// </summary>
public sealed class AttractShow
{
    public const double ClipSeconds = 25.0;

    /// <summary>Seconds of the session at which clips begin: the first shots, the Foundry Yard, just before the Foreman comes.</summary>
    private static readonly double[] Starts = [30, 59, 3];

    private int _clip = -1;
    private double _clipFor;

    public SisterId Sister => _clip % 2 == 0 ? SisterId.Tansy : SisterId.Oda;
    public double StartsAt => Starts[_clip % Starts.Length];

    /// <summary>Goes on with the next clip, so two visits in a row do not end on the same picture.</summary>
    public void Restart()
    {
        _clip++;
        _clipFor = 0;
    }

    /// <summary>Returns true when the next clip begins: after its time, or early when its fight is over.</summary>
    public bool Step(double deltaSeconds, bool isFightOver)
    {
        _clipFor += deltaSeconds;
        if (_clipFor < ClipSeconds && !isFightOver)
        {
            return false;
        }

        Restart();
        return true;
    }
}
