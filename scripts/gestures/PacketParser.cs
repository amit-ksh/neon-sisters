using System;
using System.Text.Json;

namespace NeonSisters.Gestures;

/// <summary>
/// Parses sidecar packets without allocating:
/// {"t":ms,"hands":[{"side":"Left","gesture":"Open_Palm","score":0.9,"lm":[[x,y,z],...]}]}
/// Unknown fields are ignored. Extra hands beyond <see cref="HandFrame.MaxHands"/> are skipped.
/// </summary>
public static class PacketParser
{
    public static bool TryParse(ReadOnlySpan<byte> utf8Json, HandFrame frame)
    {
        ArgumentNullException.ThrowIfNull(frame);
        frame.Reset();

        try
        {
            var reader = new Utf8JsonReader(utf8Json);
            if (!reader.Read() || reader.TokenType != JsonTokenType.StartObject)
            {
                return false;
            }

            while (reader.Read() && reader.TokenType != JsonTokenType.EndObject)
            {
                if (reader.TokenType != JsonTokenType.PropertyName)
                {
                    return false;
                }

                if (reader.ValueTextEquals("t"u8))
                {
                    reader.Read();
                    frame.TimestampMs = reader.TryGetInt64(out var ms) ? ms : (long)reader.GetDouble();
                }
                else if (reader.ValueTextEquals("hands"u8))
                {
                    reader.Read();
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
                }
                else
                {
                    reader.Read();
                    reader.Skip();
                }
            }

            return reader.TokenType == JsonTokenType.EndObject;
        }
        catch (Exception exception) when (exception is JsonException or InvalidOperationException or FormatException)
        {
            frame.Reset();
            return false;
        }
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

        if (reader.ValueTextEquals("Open_Palm"u8)) return GestureKind.OpenPalm;
        if (reader.ValueTextEquals("Closed_Fist"u8)) return GestureKind.ClosedFist;
        if (reader.ValueTextEquals("Pointing_Up"u8)) return GestureKind.PointingUp;
        if (reader.ValueTextEquals("Thumb_Up"u8)) return GestureKind.ThumbUp;
        if (reader.ValueTextEquals("Thumb_Down"u8)) return GestureKind.ThumbDown;
        if (reader.ValueTextEquals("Victory"u8)) return GestureKind.Victory;
        if (reader.ValueTextEquals("ILoveYou"u8)) return GestureKind.ILoveYou;
        return GestureKind.None;
    }
}
