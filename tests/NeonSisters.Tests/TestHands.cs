using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NeonSisters.Gestures;

namespace NeonSisters.Tests;

/// <summary>Builds packets from the hand shapes in gesture/poses.json, which gesture/poses.py uses too.</summary>
internal static class TestHands
{
    private static readonly Dictionary<string, double[][]> Shapes =
        JsonSerializer.Deserialize<Dictionary<string, double[][]>>(File.ReadAllText(DataPath("poses.json")))!;

    public static string DataPath(string file) => Path.Combine(AppContext.BaseDirectory, "data", file);

    public static HandFrame Frame(params TestHand[] hands) => FrameAt(0, hands);

    public static HandFrame FrameAt(double seconds, params TestHand[] hands)
    {
        var frame = new HandFrame { TimestampMs = (long)Math.Round(seconds * 1000), HandCount = hands.Length };
        for (var index = 0; index < hands.Length; index++)
        {
            Fill(frame.Hands[index], hands[index]);
        }

        return frame;
    }

    public static HandSample Sample(TestHand hand) => Frame(hand).Hands[0];

    /// <summary>A hand whose fingers all measure the same: tip distance divided by middle joint distance from the wrist.</summary>
    public static HandSample WithFingerRatio(double ratio, bool index = true, bool middle = true, bool ring = true, bool pinky = true)
    {
        var sample = Sample(new TestHand("Closed_Fist"));
        var stretched = new[] { index, middle, ring, pinky };
        for (var finger = 0; finger < stretched.Length; finger++)
        {
            var joint = 6 + 4 * finger;
            for (var axis = 0; axis < 3 && stretched[finger]; axis++)
            {
                var wrist = sample.RawLandmarks[axis];
                sample.RawLandmarks[3 * (joint + 2) + axis] = (float)(wrist + (sample.RawLandmarks[3 * joint + axis] - wrist) * ratio);
            }
        }

        return sample;
    }

    private static void Fill(HandSample sample, TestHand hand)
    {
        var points = Shapes[hand.Shape].Select(p => Turned(p, hand)).ToArray();
        var knuckle = points[GestureMath.MiddleKnuckle];
        sample.Gesture = Enum.TryParse<GestureKind>(hand.Gesture.Replace("_", ""), out var kind) ? kind : GestureKind.None;
        sample.Score = hand.Score;
        sample.ValidLandmarks = points.Length;
        for (var index = 0; index < points.Length; index++)
        {
            sample.RawLandmarks[3 * index] = (float)(hand.X + (points[index].X - knuckle.X) * hand.Size / HandGeometry.PictureAspect);
            sample.RawLandmarks[3 * index + 1] = (float)(hand.Y + (points[index].Y - knuckle.Y) * hand.Size);
            sample.RawLandmarks[3 * index + 2] = (float)(points[index].Z * hand.Size / HandGeometry.PictureAspect);
        }
    }

    private static (double X, double Y, double Z) Turned(double[] point, TestHand hand)
    {
        var (x, y, z) = (point[0], point[1], point[2]);
        (x, z) = Rotate(x, z, hand.Turn);
        (y, z) = Rotate(y, z, hand.Nod);
        (x, y) = Rotate(x, y, hand.Roll);
        return (x, y, z);
    }

    private static (double A, double B) Rotate(double a, double b, double degrees)
    {
        var (sin, cos) = Math.SinCos(degrees * Math.PI / 180);
        return (a * cos - b * sin, a * sin + b * cos);
    }
}
