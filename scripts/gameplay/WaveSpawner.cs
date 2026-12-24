namespace NeonSisters.Gameplay;

/// <summary>Reads the spawn table of a <see cref="WaveScript"/> and says who comes next.</summary>
internal sealed class WaveSpawner
{
    /// <summary>With nobody left for this long, an extra clatterpail comes, if there is still time for it.</summary>
    public const double FillerSeconds = 1.0;
    public const double FillerRoomSeconds = 4.0;
    public const float FillerDistance = 22f;

    private readonly WaveScript _script;
    private int _next;
    private double _emptyFor;

    public WaveSpawner(WaveScript script) => _script = script;

    /// <summary>Call once per step, before <see cref="Take"/>.</summary>
    /// <param name="deltaSeconds">Length of the step.</param>
    /// <param name="elapsed">Second of the session. The time on the rail does not count as empty: nobody should be there.</param>
    /// <param name="alive">Enemies in the fight.</param>
    public void Step(double deltaSeconds, double elapsed, int alive) =>
        _emptyFor = alive > 0 || _script.PartAt(elapsed).IsRail ? 0 : _emptyFor + deltaSeconds;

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

        if (part.IsRail || alive >= _script.LimitAt(elapsed))
        {
            return null;
        }

        if (_next < _script.Spawns.Length && _script.Spawns[_next].Second <= elapsed)
        {
            return _script.Spawns[_next++];
        }

        if (!_script.HasFiller || alive > 0 || _emptyFor < FillerSeconds || part.End - elapsed <= FillerRoomSeconds)
        {
            return null;
        }

        _emptyFor = 0;
        return new SpawnOrder(elapsed, EnemyKind.Clatterpail, FillerDistance, fillerLane);
    }
}
