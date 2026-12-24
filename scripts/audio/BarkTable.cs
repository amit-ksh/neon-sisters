using System;
using System.Collections.Generic;
using System.Linq;
using NeonSisters.Gameplay;

namespace NeonSisters.Audio;

/// <summary>All lines of both sisters. The same table stands in docs/AUDIO.md section 4, and a test compares them.</summary>
public static class BarkTable
{
    public const int LinesPerKind = 3;

    private static readonly Dictionary<BarkKind, string[]> Tansy = new()
    {
        [BarkKind.Select] =
        [
            "Ooh, me! Pick me! I brought jam!",
            "Kettle's on, love.",
            "You've got the hands, I've got the noise!"
        ],
        [BarkKind.Start] =
        [
            "Evening, tin-heads! Shift's over!",
            "Right, who ordered the racket?",
            "Come on then, you rusty lot!"
        ],
        [BarkKind.Shoot] =
        [
            "Hot rivets! Mind your fingers!",
            "That one squeaked!",
            "I call that one Gerald!"
        ],
        [BarkKind.Hit] =
        [
            "Oi! Mind the coat!",
            "Ow! Rude!",
            "I felt that in my wellies!"
        ],
        [BarkKind.Special] =
        [
            "Jam's up!",
            "Catch! And catch! And catch!",
            "Family recipe!"
        ],
        [BarkKind.Ultimate] =
        [
            "It's the last night of the fair!",
            "Light every single one!",
            "Look up, Cinderwick!"
        ],
        [BarkKind.LowHp] =
        [
            "Bit wobbly! Bit wobbly!",
            "Kettle's nearly dry!",
            "This is fine, I've had worse picnics!"
        ],
        [BarkKind.Win] =
        [
            "Did you hear that? Did everyone hear that?",
            "Bells one, bosses nil!",
            "Again! Can we do it again?"
        ],
        [BarkKind.Lose] =
        [
            "Right. Bigger kettle.",
            "Don't tell my sister.",
            "I meant to do that! Mostly!"
        ],
        [BarkKind.Idle] =
        [
            "Hello? Is this thing on? Are you on?",
            "I'll just rearrange my jars, then.",
            "Poke something! Go on!"
        ]
    };

    private static readonly Dictionary<BarkKind, string[]> Oda = new()
    {
        [BarkKind.Select] =
        [
            "I'll carry it.",
            "Quiet work. Loud bell.",
            "Stand behind me."
        ],
        [BarkKind.Start] =
        [
            "Right on time. Let's begin.",
            "One street at a time.",
            "Clock out. Or be clocked out."
        ],
        [BarkKind.Shoot] =
        [
            "Count it. One.",
            "Hold still.",
            "There's the note."
        ],
        [BarkKind.Hit] =
        [
            "Noted.",
            "That all?",
            "I've had worse Mondays."
        ],
        [BarkKind.Special] =
        [
            "Mind your ears.",
            "Everybody down.",
            "This one's for the foundry."
        ],
        [BarkKind.Ultimate] =
        [
            "Midnight.",
            "Twelve strokes. Keep up.",
            "Listen, Cinderwick."
        ],
        [BarkKind.LowHp] =
        [
            "Still standing.",
            "Breathe. Then swing.",
            "Not tonight."
        ],
        [BarkKind.Win] =
        [
            "Shift's done. Go home.",
            "That's one debt paid.",
            "She'd have liked that noise."
        ],
        [BarkKind.Lose] =
        [
            "I'll be back at six.",
            "Don't tell my sister.",
            "Bent. Not broken."
        ],
        [BarkKind.Idle] =
        [
            "I can wait.",
            "Raise your hand when you're ready.",
            "The bell isn't getting lighter."
        ]
    };

    private static readonly Bark[][][] Lines = Enum.GetValues<SisterId>()
        .Select(sister => Enum.GetValues<BarkKind>().Select(kind => Make(sister, kind)).ToArray()).ToArray();

    public static IReadOnlyList<Bark> Of(SisterId sister, BarkKind kind) => Lines[(int)sister][(int)kind];

    public static IEnumerable<Bark> All => Lines.SelectMany(sister => sister).SelectMany(kind => kind);

    private static Bark[] Make(SisterId sister, BarkKind kind) =>
        (sister == SisterId.Tansy ? Tansy : Oda)[kind].Select((text, index) => new Bark(sister, kind, index + 1, text)).ToArray();
}
