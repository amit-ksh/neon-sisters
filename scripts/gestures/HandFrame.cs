namespace NeonSisters.Gestures;

/// <summary>The newest packet from the gesture sidecar. Reused for every packet.</summary>
public sealed class HandFrame
{
    public const int MaxHands = 2;

    public HandFrame()
    {
        Hands = new HandSample[MaxHands];
        for (var index = 0; index < MaxHands; index++)
        {
            Hands[index] = new HandSample();
        }
    }

    /// <summary>Sidecar timestamp in milliseconds since it started.</summary>
    public long TimestampMs { get; internal set; }

    public int HandCount { get; internal set; }

    public HandSample[] Hands { get; }

    public void Reset()
    {
        TimestampMs = 0;
        HandCount = 0;
        for (var index = 0; index < Hands.Length; index++)
        {
            Hands[index].Reset();
        }
    }
}
