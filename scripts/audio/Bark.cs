using NeonSisters.Gameplay;

namespace NeonSisters.Audio;

/// <param name="Sister">Who speaks.</param>
/// <param name="Kind">Why.</param>
/// <param name="Number">1 to 3.</param>
/// <param name="Text">What she says, for the subtitle.</param>
public sealed record Bark(SisterId Sister, BarkKind Kind, int Number, string Text)
{
    public const string Folder = "res://assets/audio/voice/";

    /// <summary>Of the recording, without extension.</summary>
    public string Path
    {
        get
        {
            var sister = Sister.ToString().ToLowerInvariant();
            return $"{Folder}{sister}/{sister}_{Kind.ToString().ToLowerInvariant()}_{Number:00}";
        }
    }
}
