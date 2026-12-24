using System;

namespace NeonSisters.Gameplay;

/// <summary>Where the five lanes run (docs/GDD.md section 7): straight lines from far away to the front line.</summary>
public static class Lanes
{
    public const int Count = 5;

    /// <summary>Where the far ends are given, in metres in front of the camera.</summary>
    public const float FarDistance = 26f;

    private static readonly float[] AtFrontLine = [-2.4f, -0.9f, 0.6f, 2.1f, 3.6f];
    private static readonly float[] FarAway = [-6.4f, -3.0f, 0.6f, 4.2f, 7.6f];

    /// <param name="lane">1 to 5, from left to right. A fraction lies between two lanes.</param>
    /// <param name="distance">Metres in front of the camera.</param>
    public static float X(float lane, float distance)
    {
        var left = Math.Clamp((int)lane, 1, Count - 1);
        var way = Way(distance);
        return float.Lerp(LaneX(left, way), LaneX(left + 1, way), lane - left);
    }

    private static float LaneX(int lane, float way) => float.Lerp(AtFrontLine[lane - 1], FarAway[lane - 1], way);

    /// <summary>0 at the front line, 1 at the far end.</summary>
    public static float Way(float distance) => Math.Clamp((distance - Tuning.FrontLine) / (FarDistance - Tuning.FrontLine), 0f, 1f);
}
