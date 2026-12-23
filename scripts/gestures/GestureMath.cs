using System;

namespace NeonSisters.Gestures;

public static class GestureMath
{
    public const int Wrist = 0;
    public const int ThumbTip = 4;
    public const int IndexTip = 8;
    /// <summary>Base of the middle finger: the steadiest point on the hand, it barely moves when the hand opens or closes.</summary>
    public const int MiddleKnuckle = 9;

    /// <summary>
    /// Maps a normalised camera coordinate to normalised screen space (0..1).
    /// The outer <paramref name="activeMargin"/> of the camera image is cut off so players can reach
    /// the screen edges without moving their hand out of view. The result is clamped to 0..1.
    /// </summary>
    public static (double X, double Y) CameraToScreen(double cameraX, double cameraY, double activeMargin, bool mirrorX)
    {
        if (!(activeMargin >= 0) || !(activeMargin < 0.5))
        {
            throw new ArgumentOutOfRangeException(nameof(activeMargin), "Must be in [0, 0.5).");
        }

        var span = 1.0 - 2.0 * activeMargin;
        var x = Math.Clamp((cameraX - activeMargin) / span, 0.0, 1.0);
        var y = Math.Clamp((cameraY - activeMargin) / span, 0.0, 1.0);
        return (mirrorX ? 1.0 - x : x, y);
    }
}
