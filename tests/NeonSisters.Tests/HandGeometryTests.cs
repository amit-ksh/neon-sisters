using System;
using System.IO;
using System.Text.RegularExpressions;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class HandGeometryTests
{
    [Theory]
    [InlineData("Closed_Fist", GestureKind.ClosedFist)]
    [InlineData("Thumb_Up", GestureKind.ClosedFist)]
    [InlineData("Open_Palm", GestureKind.OpenPalm)]
    [InlineData("Victory", GestureKind.Victory)]
    [InlineData("Pointing_Up", GestureKind.None)]
    [InlineData("Three", GestureKind.None)]
    public void FingersDecideFromEverySide(string shape, GestureKind expected)
    {
        for (var turn = 0; turn < 360; turn += 45)
        {
            for (var nod = -60; nod <= 60; nod += 30)
            {
                for (var roll = -90; roll <= 90; roll += 45)
                {
                    var hand = new TestHand(shape) { Turn = turn, Nod = nod, Roll = roll };
                    Assert.True(expected == HandGeometry.ReadShape(TestHands.Sample(hand)), $"{hand}");
                }
            }
        }
    }

    [Theory]
    [InlineData(1.05, GestureKind.ClosedFist)]
    [InlineData(1.15, GestureKind.OpenPalm)]
    public void FingerIsStretchedFromElevenTenthsOn(double ratio, GestureKind expected) =>
        Assert.Equal(expected, HandGeometry.ReadShape(TestHands.WithFingerRatio(ratio)));

    [Theory]
    [InlineData(false, false, false, false, GestureKind.ClosedFist)]
    [InlineData(false, false, true, false, GestureKind.ClosedFist)]
    [InlineData(false, false, false, true, GestureKind.ClosedFist)]
    [InlineData(false, false, true, true, GestureKind.None)]
    [InlineData(true, true, false, false, GestureKind.Victory)]
    [InlineData(true, true, true, false, GestureKind.None)]
    [InlineData(true, true, false, true, GestureKind.None)]
    [InlineData(true, true, true, true, GestureKind.OpenPalm)]
    [InlineData(true, false, false, false, GestureKind.None)]
    [InlineData(false, true, false, false, GestureKind.None)]
    [InlineData(true, false, true, true, GestureKind.None)]
    [InlineData(false, true, true, true, GestureKind.None)]
    public void FistForgivesOneFingerAndVictoryNone(bool index, bool middle, bool ring, bool pinky, GestureKind expected) =>
        Assert.Equal(expected, HandGeometry.ReadShape(TestHands.WithFingerRatio(1.3, index, middle, ring, pinky)));

    [Theory]
    [InlineData("Three", "Open_Palm", 0.56f, GestureKind.OpenPalm)]
    [InlineData("Three", "Open_Palm", 0.54f, GestureKind.None)]
    [InlineData("Three", "Pointing_Up", 0.99f, GestureKind.None)]
    [InlineData("Closed_Fist", "Victory", 0.99f, GestureKind.ClosedFist)]
    public void TrackerNameCountsOnlyWhenTheFingersAreUnclear(string shape, string name, float score, GestureKind expected) =>
        Assert.Equal(expected, HandGeometry.ReadShape(TestHands.Sample(new TestHand(shape) { Gesture = name, Score = score })));

    [Fact]
    public void SizeSurvivesTurningTheHandAndPointingTheForearmAtTheCamera()
    {
        Assert.Equal(0.08, HandGeometry.Size(TestHands.Sample(new TestHand("Open_Palm"))), 4);
        Assert.Equal(0.08, HandGeometry.Size(TestHands.Sample(new TestHand("Open_Palm") { Turn = 80 })), 4);
        Assert.Equal(0.08, HandGeometry.Size(TestHands.Sample(new TestHand("Open_Palm") { Roll = 90 })), 4);
        // The forearm points at the camera: the row of knuckles is 0.65 hand units wide, times 1.4.
        Assert.Equal(0.0728, HandGeometry.Size(TestHands.Sample(new TestHand("Open_Palm") { Nod = 85 })), 3);
    }

    [Fact]
    public void HandWithMissingPointsIsNoHand()
    {
        var sample = TestHands.Sample(new TestHand("Closed_Fist") { Gesture = "Closed_Fist", Score = 1 });
        sample.ValidLandmarks = 20;
        Assert.Equal(0f, HandGeometry.Size(sample));
        Assert.Equal(GestureKind.None, HandGeometry.ReadShape(sample));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(35, 35)]
    [InlineData(-90, 90)]
    [InlineData(180, 180)]
    public void TiltIsMeasuredFromStraightUp(double roll, float expected) =>
        Assert.Equal(expected, HandGeometry.TiltDegrees(TestHands.Sample(new TestHand("Open_Palm") { Roll = roll })), 0.1f);

    [Fact]
    public void TrackerSettingsMatchTheGame()
    {
        var script = File.ReadAllText(TestHands.DataPath("hand_server.py"));
        Assert.Equal(4, HandFrame.MaxHands);
        Assert.Matches(new Regex(@"^MAX_HANDS = 4\r?$", RegexOptions.Multiline), script);
        Assert.Matches(new Regex(@"^CONFIDENCE = 0\.3\r?$", RegexOptions.Multiline), script);
        Assert.Contains("num_hands=MAX_HANDS", script, StringComparison.Ordinal);
        Assert.Contains("cv2.CAP_PROP_FRAME_WIDTH, 640", script, StringComparison.Ordinal);
        Assert.Contains("cv2.CAP_PROP_FRAME_HEIGHT, 480", script, StringComparison.Ordinal);
        Assert.Equal(640f / 480f, HandGeometry.PictureAspect);
        foreach (var setting in new[] { "min_hand_detection_confidence", "min_hand_presence_confidence", "min_tracking_confidence" })
        {
            Assert.Contains(setting + "=CONFIDENCE", script, StringComparison.Ordinal);
        }
    }
}
