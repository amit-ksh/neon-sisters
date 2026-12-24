namespace NeonSisters.Gameplay;

/// <summary>Simple waves of clatterpails until the wave script of build step 5 takes over.</summary>
internal sealed class WaveSpawner
{
    public const float SpawnDistance = 26f;

    private double _untilNext = 1.0;

    /// <summary>Returns true when one enemy should appear now.</summary>
    public bool Step(double deltaSeconds, double elapsed, int alive)
    {
        _untilNext -= deltaSeconds;
        var limit = elapsed < 8 ? 2 : elapsed < 27 ? 4 : elapsed < 45 ? 5 : 7;
        if (_untilNext > 0 || alive >= limit)
        {
            return false;
        }

        _untilNext = elapsed < 27 ? 1.4 : 0.9;
        return true;
    }
}
