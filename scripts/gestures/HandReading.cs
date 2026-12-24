namespace NeonSisters.Gestures;

/// <summary>
/// One hand in the newest camera picture. X and Y are 0..1, Size is in picture heights,
/// TiltDegrees is 0 when the fingers point up. The shape is not debounced, but IsLowered (the arm hangs down) is.
/// </summary>
public readonly record struct HandReading(
    bool IsTracked, float X, float Y, float Size, GestureKind Shape = GestureKind.None, float TiltDegrees = 0f, bool IsLowered = false)
{
    public const float RaisedTiltDegrees = 40f;

    /// <summary>A raised palm is in the upper three quarters of the picture.</summary>
    public const float RaisedLowestY = 0.75f;
    public const float RaisedMinimumSize = 0.05f;

    /// <summary>An open palm held up toward the camera: how somebody starts a visit (docs/BOOTH.md section 1).</summary>
    public bool IsRaisedPalm => this is
    {
        IsTracked: true, Shape: GestureKind.OpenPalm, TiltDegrees: <= RaisedTiltDegrees, Y: <= RaisedLowestY, Size: >= RaisedMinimumSize
    };

    /// <summary>A hanging arm reads as an open palm whatever its fingers do: resting guards, and never attacks or confirms.</summary>
    public static HandReading Of(HandSample hand, bool isLowered = false) => new(
        true,
        hand.X(GestureMath.MiddleKnuckle),
        hand.Y(GestureMath.MiddleKnuckle),
        HandGeometry.Size(hand),
        isLowered ? GestureKind.OpenPalm : HandGeometry.ReadShape(hand),
        HandGeometry.TiltDegrees(hand),
        isLowered);
}
