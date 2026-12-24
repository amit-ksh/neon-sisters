using System;

namespace NeonSisters.Gestures;

/// <summary>
/// Reads size, tilt and shape of a hand from its 21 points (docs/GESTURES.md section 2). The fingers decide;
/// the tracker's own gesture name is only a second opinion, because it misses most hands that are not seen from the front.
/// </summary>
public static class HandGeometry
{
    /// <summary>The tracker captures 640x480, so one normalised x (or z) unit is 4/3 of a normalised y unit.</summary>
    public const float PictureAspect = 4f / 3f;

    /// <summary>A finger is stretched when its tip is this much further from the wrist than its middle joint.</summary>
    public const float StretchedRatio = 1.1f;

    /// <summary>From this score on the tracker's own gesture name counts when the fingers are unclear.</summary>
    public const float MinimumModelScore = 0.55f;

    /// <summary>Further from straight up than this, the arm hangs or rests at the hip.</summary>
    public const float LoweredTiltDegrees = 100f;

    /// <summary>Closer to straight up than this, a lowered arm is up again. A hand held level does not change back and forth.</summary>
    public const float RaisedTiltDegrees = 90f;

    /// <summary>When wrist to middle knuckle looks shorter than this share of the hand, the forearm points at the camera.</summary>
    public const float FlatShare = 0.7f;

    /// <summary>Makes the row of knuckles as long as wrist to middle knuckle on an average hand.</summary>
    public const float KnuckleRowFactor = 1.4f;

    private const int IndexKnuckle = 5;
    private const int PinkyKnuckle = 17;
    private const int FirstMiddleJoint = 6;
    private const int PointsPerFinger = 4;
    private const int JointToTip = 2;

    /// <summary>
    /// Size in picture heights: wrist to middle knuckle, or the row of knuckles when the forearm points at the camera.
    /// 0 when points are missing.
    /// </summary>
    public static float Size(HandSample hand) =>
        hand.ValidLandmarks < HandSample.LandmarkCount
            ? 0f
            : MathF.Max(
                FlatDistance(hand, GestureMath.Wrist, GestureMath.MiddleKnuckle),
                KnuckleRowFactor * FlatDistance(hand, IndexKnuckle, PinkyKnuckle));

    /// <summary>Angle between the hand and straight up: 0 = fingers to the ceiling, 90 = sideways, 180 = hanging down.</summary>
    public static float TiltDegrees(HandSample hand)
    {
        var right = (hand.X(GestureMath.MiddleKnuckle) - hand.X(GestureMath.Wrist)) * PictureAspect;
        var up = hand.Y(GestureMath.Wrist) - hand.Y(GestureMath.MiddleKnuckle);
        return MathF.Abs(MathF.Atan2(right, up)) * (180f / MathF.PI);
    }

    /// <summary>True when the fingers point down. A hand that points at the camera is up, whatever its tilt says.</summary>
    public static bool IsLowered(HandSample hand, bool wasLowered = false) =>
        TiltDegrees(hand) > (wasLowered ? RaisedTiltDegrees : LoweredTiltDegrees)
        && FlatDistance(hand, GestureMath.Wrist, GestureMath.MiddleKnuckle) >= FlatShare * Size(hand);

    /// <summary>Fist, palm, victory, or <see cref="GestureKind.None"/> for every other shape.</summary>
    public static GestureKind ReadShape(HandSample hand)
    {
        if (hand.ValidLandmarks < HandSample.LandmarkCount)
        {
            return GestureKind.None;
        }

        var shape = ReadFingers(IsStretched(hand, 0), IsStretched(hand, 1), IsStretched(hand, 2), IsStretched(hand, 3));
        if (shape != GestureKind.None)
        {
            return shape;
        }

        return hand.Score >= MinimumModelScore && IsUsed(hand.Gesture) ? hand.Gesture : GestureKind.None;
    }

    /// <summary>The shapes that do something in the game. All others only aim.</summary>
    public static bool IsUsed(GestureKind kind) =>
        kind is GestureKind.ClosedFist or GestureKind.OpenPalm or GestureKind.Victory;

    /// <summary>The thumb is left out on purpose: people put it inside or outside the fist.</summary>
    private static GestureKind ReadFingers(bool index, bool middle, bool ring, bool pinky)
    {
        if (!index && !middle)
        {
            return ring && pinky ? GestureKind.None : GestureKind.ClosedFist;
        }

        if (!index || !middle || ring != pinky)
        {
            return GestureKind.None;
        }

        return ring ? GestureKind.OpenPalm : GestureKind.Victory;
    }

    private static bool IsStretched(HandSample hand, int finger)
    {
        var joint = FirstMiddleJoint + finger * PointsPerFinger;
        return Distance(hand, GestureMath.Wrist, joint + JointToTip) > StretchedRatio * Distance(hand, GestureMath.Wrist, joint);
    }

    private static float Distance(HandSample hand, int a, int b)
    {
        var flat = FlatDistance(hand, a, b);
        var depth = (hand.Z(a) - hand.Z(b)) * PictureAspect;
        return MathF.Sqrt(flat * flat + depth * depth);
    }

    private static float FlatDistance(HandSample hand, int a, int b)
    {
        var dx = (hand.X(a) - hand.X(b)) * PictureAspect;
        var dy = hand.Y(a) - hand.Y(b);
        return MathF.Sqrt(dx * dx + dy * dy);
    }
}
