using System;

namespace NeonSisters.Gestures;

/// <summary>
/// One tracked hand. Landmark coordinates are normalised (0..1) in selfie (mirrored) space:
/// x = 0 is the left edge of the screen the player sees, y = 0 is the top.
/// The landmark buffer is preallocated so parsing a packet does not allocate.
/// </summary>
public sealed class HandSample
{
    public const int LandmarkCount = 21;
    public const int FloatsPerLandmark = 3;

    private readonly float[] _landmarks = new float[LandmarkCount * FloatsPerLandmark];

    public HandSide Side { get; internal set; }
    public GestureKind Gesture { get; internal set; }
    public float Score { get; internal set; }

    /// <summary>How many landmarks the last packet contained (0..21).</summary>
    public int ValidLandmarks { get; internal set; }

    internal float[] RawLandmarks => _landmarks;

    public float X(int index) => _landmarks[CheckedOffset(index)];
    public float Y(int index) => _landmarks[CheckedOffset(index) + 1];
    public float Z(int index) => _landmarks[CheckedOffset(index) + 2];

    public void Reset()
    {
        Side = HandSide.Unknown;
        Gesture = GestureKind.None;
        Score = 0f;
        ValidLandmarks = 0;
        Array.Clear(_landmarks);
    }

    internal void MirrorX()
    {
        for (var index = 0; index < ValidLandmarks; index++)
        {
            _landmarks[index * FloatsPerLandmark] = 1f - _landmarks[index * FloatsPerLandmark];
        }
    }

    private static int CheckedOffset(int index)
    {
        if ((uint)index >= LandmarkCount)
        {
            throw new ArgumentOutOfRangeException(nameof(index));
        }

        return index * FloatsPerLandmark;
    }
}
