using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;
using NeonSisters.Audio;
using NeonSisters.Core;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public partial class SoundTests
{
    /// <summary>Played by the menus and the guard, not by an event of the fight.</summary>
    private static readonly Sound[] FromElsewhere = [Sound.GuardUp, Sound.UiHover, Sound.UiHold, Sound.UiConfirm, Sound.UiLetter];

    [GeneratedRegex(@"^\| ([a-z]+)_(\d\d) \| (.+?) \| (.+?) \|\r?$", RegexOptions.Multiline)]
    private static partial Regex LineRow();

    private static string Root([CallerFilePath] string here = "") => Path.GetFullPath(Path.Combine(Path.GetDirectoryName(here)!, "..", ".."));

    private static string FileOf(string path) => Path.Combine(Root(), path["res://".Length..].Replace('/', Path.DirectorySeparatorChar));

    private static IEnumerable<string> AllPaths() =>
        SoundTable.All.SelectMany(sound => Enumerable.Range(0, SoundTable.TakesOf(sound)).Select(take => SoundTable.PathOf(sound, take)))
            .Concat(BarkTable.All.Select(bark => bark.Path))
            .Concat(Enum.GetValues<Track>().Select(TrackList.PathOf));

    private static Sound? SoundOf(BattleEventKind kind, float value, SisterId sister, EnemyKind enemy = EnemyKind.Clatterpail) =>
        SoundTable.Of(new BattleEvent(kind, Vector3.Zero, value, 0, enemy), sister);

    [Fact]
    public void EverySoundHasAFileAndEveryFileASound()
    {
        var paths = AllPaths().ToArray();
        Assert.Equal(paths.Length, paths.Distinct().Count());
        Assert.All(paths, path => Assert.NotNull(SoundFiles.Find(FileOf(path), File.Exists)));
        var known = paths.Select(FileOf).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var files = Directory.EnumerateFiles(Path.Combine(Root(), "assets", "audio"), "*", SearchOption.AllDirectories)
            .Where(file => SoundFiles.Endings.Contains(Path.GetExtension(file)));
        Assert.All(files, file => Assert.Contains(Path.ChangeExtension(file, null), known));
    }

    [Fact]
    public void EverySoundStillToMakeIsOnTheList()
    {
        var list = File.ReadAllText(Path.Combine(Root(), "docs", "ASSET_TODO.md"));
        Assert.All(AllPaths(), path => Assert.Contains($"| `{path["res://".Length..]}` |", list));
        Assert.All(BarkTable.All, bark => Assert.Contains($"| `{bark.Path["res://".Length..]}` | \"{bark.Text}\" |", list));
    }

    [Fact]
    public void EveryEffectIsPlayedBySomething()
    {
        var played = new HashSet<Sound>(FromElsewhere);
        foreach (var kind in Enum.GetValues<BattleEventKind>())
        {
            foreach (var value in new[] { 0f, 1f, 2f })
            {
                foreach (var enemy in Enum.GetValues<EnemyKind>())
                {
                    played.UnionWith(Enum.GetValues<SisterId>().Select(sister => SoundOf(kind, value, sister, enemy)).OfType<Sound>());
                }
            }
        }

        Assert.Empty(SoundTable.All.Except(played));
    }

    [Theory]
    [InlineData(BattleEventKind.PowerStarted, PowerKind.Special, SisterId.Tansy, Sound.SpecialTansy)]
    [InlineData(BattleEventKind.PowerStarted, PowerKind.Special, SisterId.Oda, Sound.SpecialOda)]
    [InlineData(BattleEventKind.PowerStarted, PowerKind.Ultimate, SisterId.Tansy, Sound.UltTansy)]
    [InlineData(BattleEventKind.PowerStarted, PowerKind.Ultimate, SisterId.Oda, Sound.UltOda)]
    [InlineData(BattleEventKind.ClapperReady, PowerKind.Special, SisterId.Oda, Sound.ClapperHalf)]
    [InlineData(BattleEventKind.ClapperReady, PowerKind.Ultimate, SisterId.Oda, Sound.ClapperFull)]
    public void PowersHaveTheirOwnSound(BattleEventKind kind, PowerKind power, SisterId sister, Sound sound) =>
        Assert.Equal(sound, SoundOf(kind, (float)power, sister));

    [Fact]
    public void OnlyTheBoilerbackFallsLoudly()
    {
        Assert.Equal(Sound.KillBig, SoundOf(BattleEventKind.EnemyKilled, 0, SisterId.Tansy, EnemyKind.Boilerback));
        Assert.Equal(Sound.KillSmall, SoundOf(BattleEventKind.EnemyKilled, 0, SisterId.Tansy, EnemyKind.Lamplugger));
        // Six jars burst in the sound of the party already.
        Assert.Null(SoundOf(BattleEventKind.JarBurst, 0, SisterId.Tansy));
        Assert.Equal(Sound.JarBurst, SoundOf(BattleEventKind.JarBurst, 2.2f, SisterId.Tansy));
    }

    [Theory]
    [InlineData(new[] { ".ogg", ".mp3", ".wav" }, ".ogg")]
    [InlineData(new[] { ".mp3", ".wav" }, ".mp3")]
    [InlineData(new[] { ".wav" }, ".wav")]
    [InlineData(new string[0], null)]
    public void ARealRecordingGoesBeforeTheStandIn(string[] there, string? taken) =>
        Assert.Equal(taken == null ? null : "a/b" + taken, SoundFiles.Find("a/b", path => there.Contains(Path.GetExtension(path))));

    /// <summary>The words are written down twice: for people and for the game.</summary>
    [Fact]
    public void TheLinesAreThoseOfTheDocument()
    {
        var rows = LineRow().Matches(File.ReadAllText(Path.Combine(Root(), "docs", "AUDIO.md")));
        Assert.Equal(30, rows.Count);
        foreach (var sister in Enum.GetValues<SisterId>())
        {
            var written = rows.Select(row => $"{row.Groups[1].Value}_{row.Groups[2].Value} {row.Groups[3 + (int)sister].Value}");
            var spoken = BarkTable.All.Where(bark => bark.Sister == sister).Select(bark => $"{bark.Path[(bark.Path.LastIndexOf('/') + 2 + sister.ToString().Length)..]} {bark.Text}").ToArray();
            Assert.Equal(30, spoken.Length);
            Assert.Equal(written.Order(StringComparer.Ordinal), spoken.Order(StringComparer.Ordinal));
        }
    }

    [Theory]
    [InlineData(FlowState.Attract, 3, Track.Attract)]
    [InlineData(FlowState.Tutorial, 1, Track.Attract)]
    [InlineData(FlowState.Select, 1, Track.Attract)]
    [InlineData(FlowState.Intro, 3, Track.Play)]
    [InlineData(FlowState.Play, 1, Track.Play)]
    [InlineData(FlowState.Play, 2, Track.Play)]
    [InlineData(FlowState.Play, 3, Track.Boss)]
    [InlineData(FlowState.Results, 3, Track.Results)]
    [InlineData(FlowState.Initials, 3, Track.Results)]
    [InlineData(FlowState.Leaderboard, 3, Track.Attract)]
    public void EveryScreenHasItsMusic(FlowState state, int beat, Track track) => Assert.Equal(track, TrackList.For(state, beat));

    /// <summary>16-bit wave files as our generator writes them: nothing above -1 dBFS, and the music closes without a jump.</summary>
    [Fact]
    public void StandInsAreNotTooLoudAndLoopsClose()
    {
        foreach (var path in AllPaths().Select(FileOf).Where(path => File.Exists(path + ".wav")))
        {
            var bytes = File.ReadAllBytes(path + ".wav");
            var channels = BitConverter.ToInt16(bytes, 22);
            var samples = new short[(bytes.Length - 44) / 2];
            Buffer.BlockCopy(bytes, 44, samples, 0, samples.Length * 2);
            var peak = samples.Max(sample => Math.Abs((int)sample)) / 32768.0;
            Assert.True(peak < Math.Pow(10, -1 / 20.0), $"{path} peaks at {peak:0.000}");
            Assert.True(peak > 0.01, $"{path} is silent");
            if (!path.Contains("music"))
            {
                continue;
            }

            for (var channel = 0; channel < channels; channel++)
            {
                var largest = 0;
                for (var index = channel + channels; index < samples.Length; index += channels)
                {
                    largest = Math.Max(largest, Math.Abs(samples[index] - samples[index - channels]));
                }

                Assert.True(Math.Abs(samples[channel] - samples[samples.Length - channels + channel]) <= largest / 4, $"{path} jumps");
            }
        }
    }
}
