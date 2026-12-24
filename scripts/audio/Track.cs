using NeonSisters.Core;

namespace NeonSisters.Audio;

/// <summary>The four pieces of music (docs/AUDIO.md section 2).</summary>
public enum Track
{
    Attract,
    Play,
    Boss,
    Results
}

public static class TrackList
{
    public const string Folder = "res://assets/audio/music/";
    private const int BossBeat = 3;

    /// <param name="state">The screen.</param>
    /// <param name="beat">Of the fight, 1 to 3.</param>
    public static Track For(FlowState state, int beat) => state switch
    {
        FlowState.Intro => Track.Play,
        FlowState.Play => beat < BossBeat ? Track.Play : Track.Boss,
        FlowState.Results or FlowState.Initials => Track.Results,
        _ => Track.Attract
    };

    public static string PathOf(Track track) => Folder + track.ToString().ToLowerInvariant();
}
