namespace NeonSisters.Audio;

/// <summary>
/// Decides which player of a small pool plays a sound: at most so many at once and at most three of a kind, and when all
/// are busy, the least important one that ends soonest gives way. Makes no garbage.
/// </summary>
public sealed class SoundGate
{
    /// <summary>At most this many of one sound at once.</summary>
    public const int MostOfAKind = 3;

    /// <summary>Two of a kind closer together than this would only be one louder sound.</summary>
    public const double ShortestGap = 0.04;

    private readonly Voice[] _voices;

    public SoundGate(int size) => _voices = new Voice[size];

    /// <param name="sound">What wants to play.</param>
    /// <param name="now">Seconds, any clock.</param>
    /// <param name="length">Of the sound, in seconds.</param>
    /// <returns>Number of the player, or -1 when the sound is left out.</returns>
    public int Take(Sound sound, double now, double length)
    {
        var same = 0;
        var oldest = -1;
        var free = -1;
        var weakest = -1;
        for (var index = 0; index < _voices.Length; index++)
        {
            ref readonly var voice = ref _voices[index];
            if (voice.Until <= now)
            {
                free = index;
                continue;
            }

            if (voice.Sound == sound)
            {
                if (now - voice.From < ShortestGap)
                {
                    return -1;
                }

                same++;
                oldest = oldest < 0 || voice.From < _voices[oldest].From ? index : oldest;
            }

            if (weakest < 0 || IsWeaker(voice, _voices[weakest]))
            {
                weakest = index;
            }
        }

        var chosen = same >= MostOfAKind ? oldest
            : free >= 0 ? free
            : SoundTable.WeightOf(_voices[weakest].Sound) <= SoundTable.WeightOf(sound) ? weakest : -1;
        if (chosen >= 0)
        {
            _voices[chosen] = new Voice(sound, now, now + length);
        }

        return chosen;
    }

    private static bool IsWeaker(in Voice one, in Voice other)
    {
        var difference = SoundTable.WeightOf(one.Sound) - SoundTable.WeightOf(other.Sound);
        return difference < 0 || difference == 0 && one.Until < other.Until;
    }

    private readonly record struct Voice(Sound Sound, double From, double Until);
}
