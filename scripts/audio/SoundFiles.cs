using System;
using System.Collections.Generic;

namespace NeonSisters.Audio;

/// <summary>A real recording goes before our stand-in with the same name: .ogg, then .mp3, then .wav.</summary>
public static class SoundFiles
{
    public static IReadOnlyList<string> Endings { get; } = [".ogg", ".mp3", ".wav"];

    /// <param name="path">Without ending.</param>
    /// <param name="exists">Whether a file can be loaded.</param>
    public static string? Find(string path, Func<string, bool> exists)
    {
        foreach (var ending in Endings)
        {
            if (exists(path + ending))
            {
                return path + ending;
            }
        }

        return null;
    }
}
