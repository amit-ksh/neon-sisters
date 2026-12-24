using System;
using System.Collections.Generic;
using System.Text;
using NeonSisters.Gameplay;

namespace NeonSisters.Audio;

/// <summary>Files, takes and importance of the sound effects, and which event plays which (docs/AUDIO.md section 3).</summary>
public static class SoundTable
{
    public const string Folder = "res://assets/audio/sfx/";

    public static IReadOnlyList<Sound> All { get; } = Enum.GetValues<Sound>();

    /// <summary>What repeats often has several takes.</summary>
    public static int TakesOf(Sound sound) => sound switch
    {
        Sound.KettleShot or Sound.BellToll or Sound.HitTin => 3,
        Sound.KillSmall => 2,
        _ => 1
    };

    /// <summary>Sounds the player needs are the last to go when too many play at once. 0 = may go first.</summary>
    public static int WeightOf(Sound sound) => sound switch
    {
        Sound.HitTin or Sound.HitArmour or Sound.EnemyThrow or Sound.BellSwing or Sound.JarThrow or Sound.RailMove => 0,
        Sound.KettleShot or Sound.BellToll or Sound.KillSmall or Sound.JarBurst or Sound.CarboyBurst or Sound.ArmourBreak or Sound.KillBig => 1,
        _ => 2
    };

    public static bool IsInterface(Sound sound) => sound is Sound.UiHover or Sound.UiHold or Sound.UiConfirm or Sound.UiLetter or Sound.Tick or Sound.Ding;

    /// <param name="sound">Which one.</param>
    /// <param name="take">From 0.</param>
    /// <returns>Path without extension.</returns>
    public static string PathOf(Sound sound, int take) =>
        Folder + (TakesOf(sound) > 1 ? $"{FileNameOf(sound)}_{take + 1}" : FileNameOf(sound));

    /// <summary>The sound of something that happened in the fight, or null when it makes none of its own.</summary>
    public static Sound? Of(in BattleEvent item, SisterId sister) => item.Kind switch
    {
        BattleEventKind.ShotFired => Sound.KettleShot,
        BattleEventKind.JarFired or BattleEventKind.JarThrown => Sound.JarThrow,
        // The jars of the Jar Party (radius 0) burst in the sound of the party.
        BattleEventKind.JarBurst => item.Value > 0 ? Sound.JarBurst : null,
        BattleEventKind.SwingStarted => Sound.BellSwing,
        BattleEventKind.SwingLanded => Sound.BellToll,
        BattleEventKind.GreatTollLanded => Sound.BellGreat,
        BattleEventKind.EnemyHit or BattleEventKind.SlagShotDown => Sound.HitTin,
        BattleEventKind.ArmourHit or BattleEventKind.ForemanHit => Sound.HitArmour,
        BattleEventKind.ArmourBroken => Sound.ArmourBreak,
        BattleEventKind.EnemyKilled => item.EnemyKind == EnemyKind.Boilerback ? Sound.KillBig : Sound.KillSmall,
        BattleEventKind.CarboyBurst => Sound.CarboyBurst,
        BattleEventKind.TelegraphStarted or BattleEventKind.ForemanAnnounced => Sound.Telegraph,
        BattleEventKind.SlagLobbed => Sound.EnemyThrow,
        BattleEventKind.PlayerHurt => Sound.PlayerHurt,
        BattleEventKind.GuardBlocked => Sound.GuardBlock,
        BattleEventKind.GuardPerfect => Sound.GuardPerfect,
        BattleEventKind.GuardBroken => Sound.GuardBreak,
        BattleEventKind.ClapperReady => IsUltimate(item) ? Sound.ClapperFull : Sound.ClapperHalf,
        BattleEventKind.PowerStarted => IsUltimate(item)
            ? sister == SisterId.Tansy ? Sound.UltTansy : Sound.UltOda
            : sister == SisterId.Tansy ? Sound.SpecialTansy : Sound.SpecialOda,
        BattleEventKind.PowerRefused => Sound.Tick,
        BattleEventKind.ForemanArrived => Sound.BellGreat,
        BattleEventKind.ForemanShiftStarted => Sound.BossDoor,
        BattleEventKind.ForemanSlammed => Sound.BossSlam,
        BattleEventKind.KnuckleBroken => Sound.BossStun,
        BattleEventKind.ForemanDefeated => Sound.BossDeath,
        BattleEventKind.RailStarted => Sound.RailMove,
        BattleEventKind.PipReturned => Sound.Ding,
        _ => null
    };

    private static bool IsUltimate(in BattleEvent item) => (PowerKind)(int)item.Value == PowerKind.Ultimate;

    /// <summary>KettleShot = kettle_shot.</summary>
    public static string FileNameOf(Sound sound)
    {
        var name = new StringBuilder();
        foreach (var letter in sound.ToString())
        {
            if (char.IsUpper(letter) && name.Length > 0)
            {
                name.Append('_');
            }

            name.Append(char.ToLowerInvariant(letter));
        }

        return name.ToString();
    }
}
