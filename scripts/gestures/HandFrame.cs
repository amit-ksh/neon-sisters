namespace NeonSisters.Gestures;

/// <summary>One packet from the gesture sidecar. Reused for every packet.</summary>
public sealed class HandFrame
{
    /// <summary>More than the player's two, so spectators' hands cannot fill all places and lock the player out.</summary>
    public const int MaxHands = 4;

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
        foreach (var hand in Hands)
        {
            hand.Reset();
        }
    }

    /// <summary>Swaps left and right, for cameras that already send a mirrored picture.</summary>
    public void MirrorX()
    {
        for (var index = 0; index < HandCount; index++)
        {
            Hands[index].MirrorX();
        }
    }
}
