using System;

namespace NeonSisters.Gameplay;

/// <summary>How far the sisters have travelled along Night Road (docs/GDD.md section 8): they stand in a beat and ride on a rail move.</summary>
public static class RoadRide
{
    /// <summary>From one beat to the next.</summary>
    public const float MetresPerBeat = 44f;

    /// <summary>The Bell Gate lies up a ramp, which takes the last metres of the way.</summary>
    public const float ClimbMetres = 2.4f;
    public const float RampMetres = 11f;

    /// <summary>0 in the first beat, 1 in the second, 2 in the third. In between during a rail move, soft at both ends.</summary>
    public static float BeatsPassed(WaveScript script, double elapsed)
    {
        var part = script.PartAt(elapsed);
        var passed = part.Beat - 1f;
        if (!part.IsRail)
        {
            return passed;
        }

        var way = (float)Math.Clamp((elapsed - part.Start) / (part.End - part.Start), 0, 1);
        return passed + way * way * (3f - 2f * way);
    }

    /// <summary>Metres along the road.</summary>
    public static float Metres(float beatsPassed) => beatsPassed * MetresPerBeat;

    /// <summary>Metres the player stands above the first beat.</summary>
    public static float Climb(float beatsPassed) => HeightAt(Metres(beatsPassed));

    /// <summary>Height of the road above the first beat, so many metres along it.</summary>
    public static float HeightAt(float metres) => Math.Clamp(1f - (Metres(2f) - metres) / RampMetres, 0f, 1f) * ClimbMetres;

    /// <summary>How much higher the road is so far ahead than under the player. Who runs away on the ramp runs uphill.</summary>
    public static float Rise(float beatsPassed, float ahead) => HeightAt(Metres(beatsPassed) + ahead) - Climb(beatsPassed);
}
