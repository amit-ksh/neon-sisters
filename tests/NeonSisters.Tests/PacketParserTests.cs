using System;
using System.Linq;
using System.Text;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class PacketParserTests
{
    private static string Landmarks(float x, float y) =>
        "[" + string.Join(",", Enumerable.Range(0, 21).Select(i => FormattableString.Invariant($"[{x + i * 0.001f:0.####},{y:0.####},-0.01]"))) + "]";

    private static bool Parse(string json, HandFrame frame) => PacketParser.TryParse(Encoding.UTF8.GetBytes(json), frame);

    [Fact]
    public void ParsesFullPacket()
    {
        var frame = new HandFrame();
        var ok = Parse($"{{\"t\":1234,\"hands\":[{{\"side\":\"Right\",\"gesture\":\"Closed_Fist\",\"score\":0.91,\"lm\":{Landmarks(0.4f, 0.6f)}}}]}}", frame);

        Assert.True(ok);
        Assert.Equal(1234, frame.TimestampMs);
        Assert.Equal(1, frame.HandCount);
        var hand = frame.Hands[0];
        Assert.Equal(HandSide.Right, hand.Side);
        Assert.Equal(GestureKind.ClosedFist, hand.Gesture);
        Assert.Equal(0.91f, hand.Score, 4);
        Assert.Equal(21, hand.ValidLandmarks);
        Assert.Equal(0.409f, hand.X(9), 4);
        Assert.Equal(0.6f, hand.Y(20), 4);
        Assert.Equal(-0.01f, hand.Z(0), 4);
    }

    [Fact]
    public void EmptyHandsIsValidWithZeroHands()
    {
        var frame = new HandFrame();
        Assert.True(Parse("{\"t\":5,\"hands\":[]}", frame));
        Assert.Equal(0, frame.HandCount);
    }

    [Fact]
    public void UnknownFieldsAndGesturesAreIgnored()
    {
        var frame = new HandFrame();
        Assert.True(Parse("{\"v\":{\"a\":[1,2]},\"t\":7.0,\"hands\":[{\"extra\":[1,{\"b\":2}],\"side\":\"Left\",\"gesture\":\"Wave\",\"score\":0.5,\"lm\":[]}]}", frame));
        Assert.Equal(7, frame.TimestampMs);
        Assert.Equal(HandSide.Left, frame.Hands[0].Side);
        Assert.Equal(GestureKind.None, frame.Hands[0].Gesture);
        Assert.Equal(0, frame.Hands[0].ValidLandmarks);
    }

    [Fact]
    public void ExtraHandsAreSkipped()
    {
        var frame = new HandFrame();
        var hand = "{\"side\":\"Left\",\"gesture\":\"Victory\",\"score\":1}";
        Assert.True(Parse($"{{\"t\":1,\"hands\":[{string.Join(",", Enumerable.Repeat(hand, HandFrame.MaxHands + 1))}]}}", frame));
        Assert.Equal(HandFrame.MaxHands, frame.HandCount);
        Assert.Equal(GestureKind.Victory, frame.Hands[1].Gesture);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[1,2]")]
    [InlineData("{\"t\":1,\"hands\":{}}")]
    [InlineData("{\"t\":1,\"hands\":[{\"lm\":[1,2]}]}")]
    [InlineData("{\"t\":1,\"hands\":[")]
    [InlineData("{\"t\":1}")]
    [InlineData("{\"hands\":[]}")]
    [InlineData("{\"t\":\"1\",\"hands\":[]}")]
    [InlineData("{\"t\":-5,\"hands\":[]}")]
    [InlineData("{\"t\":1e300,\"hands\":[]}")]
    [InlineData("{\"t\":1,\"hands\":[{},5]}")]
    [InlineData("{\"t\":1,\"hands\":[{\"lm\":[[1e99,0,0]]}]}")]
    public void MalformedPacketsReturnFalseAndClearTheFrame(string json)
    {
        var frame = new HandFrame();
        Parse("{\"t\":1,\"hands\":[{\"gesture\":\"Open_Palm\",\"score\":1}]}", frame);

        Assert.False(Parse(json, frame));
        Assert.Equal(0, frame.HandCount);
    }

    [Fact]
    public void ReusedFrameDoesNotKeepOldLandmarks()
    {
        var frame = new HandFrame();
        Parse($"{{\"t\":1,\"hands\":[{{\"lm\":{Landmarks(0.5f, 0.5f)}}}]}}", frame);
        Parse("{\"t\":2,\"hands\":[{\"lm\":[[0.1,0.2,0.3]]}]}", frame);

        Assert.Equal(1, frame.Hands[0].ValidLandmarks);
        Assert.Equal(0f, frame.Hands[0].X(5));
    }
}
