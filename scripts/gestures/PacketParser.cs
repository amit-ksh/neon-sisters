using System;
using System.Text.Json;

namespace NeonSisters.Gestures;

/// <summary>
/// Parses sidecar packets without allocating:
/// {"t":ms,"hands":[{"side":"Left","gesture":"Open_Palm","score":0.9,"lm":[[x,y,z],...]}]}
/// Unknown fields are ignored, "t" and "hands" are required. Extra hands beyond <see cref="HandFrame.MaxHands"/> are skipped.
/// </summary>
public static class PacketParser
{
    private const double MaximumMilliseconds = 1e15;

    /// <summary>Returns false and leaves the frame empty when the packet is not usable.</summary>
    public static bool TryParse(ReadOnlySpan<byte> utf8Json, HandFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        frame.Reset();
        try
        {
            if (ParsePacket(utf8Json, frame))
            {
                return true;
            }
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            // Rubbish on the port is normal; the caller only needs to know that it was no packet.
        }

        frame.Reset();
        return false;
    }

    private static bool ParsePacket(ReadOnlySpan<byte> utf8Json, HandFrame frame)
    {
        var reader = new Utf8JsonReader(utf8Json);
        if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
        {
            return false;
        }

        var hasTime = false;
        var hasHands = false;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.ValueTextEquals("t"u8))
            {
                reader.Read();
                var milliseconds = reader.GetDouble();
                if (milliseconds is not (>= 0 and <= MaximumMilliseconds))
                {
                    return false;
                }

                frame.TimestampMs = (long)milliseconds;
                hasTime = true;
            }
            else if (reader.ValueTextEquals("hands"u8))
            {
                reader.Read();
                if (!ParseHands(ref reader, frame))
                {
                    return false;
                }

                hasHands = true;
            }
            else
            {
                reader.Read();
                reader.Skip();
            }
        }

        return hasTime && hasHands && reader.TokenType == JsonTokenType.EndObject;
    }

    private static bool ParseHands(ref Utf8JsonReader reader, HandFrame frame)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            return false;
        }

        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.StartObject)
            {
                return false;
            }

            if (frame.HandCount < frame.Hands.Length)
            {
                ParseHand(ref reader, frame.Hands[frame.HandCount]);
                frame.HandCount++;
            }
            else
            {
                reader.Skip();
            }
        }

        return true;
    }

    private static void ParseHand(ref Utf8JsonReader reader, HandSample hand)
    {
        hand.Reset();
        while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
        {
            if (reader.ValueTextEquals("side"u8))
            {
                reader.Read();
                hand.Side = reader.ValueTextEquals("Left"u8) ? HandSide.Left
                    : reader.ValueTextEquals("Right"u8) ? HandSide.Right
                    : HandSide.Unknown;
            }
            else if (reader.ValueTextEquals("gesture"u8))
            {
                reader.Read();
                hand.Gesture = ParseGesture(ref reader);
            }
            else if (reader.ValueTextEquals("score"u8))
            {
                reader.Read();
                hand.Score = reader.GetSingle();
            }
            else if (reader.ValueTextEquals("lm"u8))
            {
                reader.Read();
                ParseLandmarks(ref reader, hand);
            }
            else
            {
                reader.Read();
                reader.Skip();
            }
        }
    }

    private static void ParseLandmarks(ref Utf8JsonReader reader, HandSample hand)
    {
        if (reader.TokenType != JsonTokenType.StartArray)
        {
            throw new JsonException("lm must be an array.");
        }

        var buffer = hand.RawLandmarks;
        var landmark = 0;
        while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
        {
            if (reader.TokenType != JsonTokenType.StartArray)
            {
                throw new JsonException("Each landmark must be an [x,y,z] array.");
            }

            var component = 0;
            while (reader.Read() && reader.TokenType != JsonTokenType.EndArray)
            {
                var value = reader.GetSingle();
                if (!float.IsFinite(value))
                {
                    throw new JsonException("Landmarks must be finite.");
                }

                if (landmark < HandSample.LandmarkCount && component < HandSample.FloatsPerLandmark)
                {
                    buffer[landmark * HandSample.FloatsPerLandmark + component] = value;
                }

                component++;
            }

            landmark++;
        }

        hand.ValidLandmarks = Math.Min(landmark, HandSample.LandmarkCount);
    }

    private static GestureKind ParseGesture(ref Utf8JsonReader reader)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            return GestureKind.None;
        }

        return reader.ValueTextEquals("Open_Palm"u8) ? GestureKind.OpenPalm
            : reader.ValueTextEquals("Closed_Fist"u8) ? GestureKind.ClosedFist
            : reader.ValueTextEquals("Pointing_Up"u8) ? GestureKind.PointingUp
            : reader.ValueTextEquals("Thumb_Up"u8) ? GestureKind.ThumbUp
            : reader.ValueTextEquals("Thumb_Down"u8) ? GestureKind.ThumbDown
            : reader.ValueTextEquals("Victory"u8) ? GestureKind.Victory
            : reader.ValueTextEquals("ILoveYou"u8) ? GestureKind.LoveYou
            : GestureKind.None;
    }
}
