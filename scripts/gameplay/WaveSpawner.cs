namespace NeonSisters.Gameplay;

/// <summary>Reads the spawn table of a <see cref="WaveScript"/> and says who comes next.</summary>
internal sealed class WaveSpawner
{
    /// <summary>With too few enemies for this long, an extra clatterpail comes, if there is still time for it.</summary>
    public const double FillerSeconds = 0.5;
    public const double FillerRoomSeconds = 1.5;
    public const float FillerDistance = 22f;

    private readonly WaveScript _script;
    private int _next;
    private double _shortFor;

    public WaveSpawner(WaveScript script) => _script = script;

    /// <summary>Call once per step, before <see cref="Take"/>.</summary>
    /// <param name="deltaSeconds">Length of the step.</param>
    /// <param name="elapsed">Second of the session. The time on the rail does not count: nobody should be there.</param>
    /// <param name="alive">Enemies in the fight.</param>
    public void Step(double deltaSeconds, double elapsed, int alive) =>
        _shortFor = alive < _script.CrowdAt(elapsed).Least && !_script.PartAt(elapsed).IsRail ? _shortFor + deltaSeconds : 0;

    /// <summary>
    /// The next enemy that should appear now, or null. Call it until it returns null. Who does not fit in yet waits, and
    /// stays away for good when the beat ends.
    /// </summary>
    /// <param name="elapsed">Second of the session.</param>
    /// <param name="alive">Enemies in the fight.</param>
    /// <param name="fillerLane">Where the extra clatterpail would come.</param>
    public SpawnOrder? Take(double elapsed, int alive, int fillerLane)
    {
        var part = _script.PartAt(elapsed);
        while (_next < _script.Spawns.Length && _script.Spawns[_next].Second < part.Start)
        {
            _next++;
        }

        if (part.IsRail || alive >= _script.CrowdAt(elapsed).Most)
        {
            return null;
        }

        if (_next < _script.Spawns.Length && _script.Spawns[_next].Second <= elapsed)
        {
            return _script.Spawns[_next++];
        }

        if (_shortFor < FillerSeconds || part.End - elapsed <= FillerRoomSeconds)
        {
            return null;
        }

        _shortFor = 0;
        return new SpawnOrder(elapsed, EnemyKind.Clatterpail, FillerDistance, fillerLane);
    }
}
