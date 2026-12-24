using System;
using System.Collections.Generic;
using Godot;
using NeonSisters.Core;
using NeonSisters.Gameplay;

namespace NeonSisters.Audio;

/// <summary>
/// Plays everything that can be heard: the sounds of the fight and the menus, the music of each screen, and the
/// sisters' lines with their subtitles. The buses are in default_bus_layout.tres, the rules in docs/AUDIO.md.
/// </summary>
public partial class AudioDirector : Node
{
    private const int EffectPlayers = 16;
    private const int InterfacePlayers = 4;
    private const float PitchSpread = 0.03f;
    private const float SilentDb = -60f;

    /// <summary>The fight behind the logo must not tire the people who work at the booth.</summary>
    private const float AttractDb = -12f;
    private const float DuckDb = -6f;
    private const float DuckDownPerSecond = 60f;
    private const float DuckUpPerSecond = 15f;
    private const double CrossfadeSeconds = 0.8;
    private const double AnswerSeconds = 0.3;
    private const double SelectIdleSeconds = 8.0;
    private const double PauseIdleSeconds = 1.5;
    private const int LastSeconds = 10;
    private const int LetGoMilliseconds = 100;

    private static readonly StringName MusicBus = "Music";
    private static readonly StringName EffectBus = "SFX";
    private static readonly StringName VoiceBus = "Voice";
    private static readonly StringName InterfaceBus = "UI";

    private readonly Random _random = new();
    private readonly SoundGate _effectGate = new(EffectPlayers);
    private readonly SoundGate _interfaceGate = new(InterfacePlayers);
    private readonly AudioStreamPlayer[] _effects = new AudioStreamPlayer[EffectPlayers];
    private readonly AudioStreamPlayer[] _interface = new AudioStreamPlayer[InterfacePlayers];
    private readonly AudioStreamPlayer[] _music = new AudioStreamPlayer[2];
    private readonly AudioStreamPlayer _voice = new() { Name = "Voice", Bus = VoiceBus };
    private readonly AudioStream?[][] _sounds = new AudioStream?[SoundTable.All.Count][];
    private readonly string[][] _names = new string[SoundTable.All.Count][];
    private readonly int[] _lastTakes = new int[SoundTable.All.Count];
    private readonly AudioStream?[] _tracks = new AudioStream?[Enum.GetValues<Track>().Length];
    private readonly Dictionary<Bark, AudioStream?> _lines = [];
    private readonly List<string> _missing = [];
    private readonly BarkPicker _picker;
    private BattleView? _battle;
    private SubtitleStrip? _subtitle;
    private Track? _track;
    private int _deck;
    private double _crossfade = 1;
    private double _now;
    private float _duck;
    private FlowState _state = FlowState.Attract;
    private double _stateFor;
    private SisterId _sister;
    private SisterId? _chosen;
    private bool _wasHeld;
    private bool _wasGuarding;
    private bool _saidLow;
    private bool _saidIdle;
    private double _pausedFor;
    private int _multiplier = 1;
    private int _second;
    private BarkKind _answer;
    private double _answerAt = double.PositiveInfinity;

    public AudioDirector() => _picker = new BarkPicker(_random);

    /// <summary>The file name of everything that starts, for the state log.</summary>
    public event Action<string>? Played;

    public static bool IsMuted => AudioServer.IsBusMute(0);

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        AddPlayers(_effects, EffectBus);
        AddPlayers(_interface, InterfaceBus);
        AddPlayers(_music, MusicBus);
        AddChild(_voice);
        LoadFiles();
        _subtitle = GetNode<SubtitleStrip>("%Subtitle");
        _battle = GetNode<BattleView>("%BattleView");
        _battle.EventRaised += OnBattleEvent;
    }

    public override void _ExitTree()
    {
        if (_battle != null)
        {
            _battle.EventRaised -= OnBattleEvent;
        }

        // Sounds that still play when Godot closes are reported as lost. Its sound thread needs a moment to let go of them.
        foreach (var player in (AudioStreamPlayer[])[.. _effects, .. _interface, .. _music, _voice])
        {
            player.Stop();
            player.Stream = null;
        }

        OS.DelayMsec(LetGoMilliseconds);
    }

    public static void ToggleMute() => AudioServer.SetBusMute(0, !IsMuted);

    /// <summary>A new screen: its music, and what the sisters say to it.</summary>
    /// <param name="state">The screen.</param>
    /// <param name="sister">Who fights.</param>
    /// <param name="outcome">Of the fight that has just ended.</param>
    public void Open(FlowState state, SisterId sister, SessionOutcome outcome)
    {
        if (_state == FlowState.Results || state is FlowState.Attract or FlowState.Results)
        {
            StopVoice();
        }

        (_state, _stateFor, _sister, _chosen) = (state, 0, sister, null);
        _wasHeld = _wasGuarding = _saidLow = _saidIdle = false;
        _answerAt = double.PositiveInfinity;
        _multiplier = 1;
        _second = int.MaxValue;
        switch (state)
        {
            case FlowState.Attract:
                _picker.AwaitVisitor();
                break;
            case FlowState.Intro:
                // Where she stood in the select screen, her name is now.
                _subtitle!.Move(SubtitlePlace.Fight);
                break;
            case FlowState.Play:
                Say(sister, BarkKind.Start);
                break;
            case FlowState.Results:
                _answer = outcome == SessionOutcome.Victory ? BarkKind.Win : BarkKind.Lose;
                _answerAt = _now + Say(sister, _answer) + AnswerSeconds;
                break;
        }
    }

    /// <summary>Call every frame on the select screen.</summary>
    public void Point(SisterId? chosen)
    {
        if (_chosen == chosen)
        {
            return;
        }

        _chosen = chosen;
        if (chosen is { } sister)
        {
            Play(Sound.UiHover);
            Say(sister, BarkKind.Select);
        }
    }

    /// <summary>Call every frame with the progress of a held fist in a menu.</summary>
    public void Hold(double progress)
    {
        var isHeld = progress > 0;
        if (isHeld && !_wasHeld)
        {
            Play(Sound.UiHold);
        }

        _wasHeld = isHeld;
    }

    public void Play(Sound sound)
    {
        var isInterface = SoundTable.IsInterface(sound);
        var takes = _sounds[(int)sound];
        var take = takes.Length == 1 ? 0 : (_lastTakes[(int)sound] + 1 + _random.Next(takes.Length - 1)) % takes.Length;
        _lastTakes[(int)sound] = take;
        if (takes[take] is not { } stream)
        {
            return;
        }

        var player = (isInterface ? _interfaceGate : _effectGate).Take(sound, _now, stream.GetLength());
        if (player < 0)
        {
            return;
        }

        var speaker = (isInterface ? _interface : _effects)[player];
        speaker.Stream = stream;
        speaker.PitchScale = isInterface ? 1 : 1 + ((float)_random.NextDouble() * 2 - 1) * PitchSpread;
        speaker.VolumeDb = _state == FlowState.Attract && !isInterface ? AttractDb : 0;
        speaker.Play();
        Played?.Invoke(_names[(int)sound][take]);
    }

    public override void _Process(double delta)
    {
        _now += delta;
        _stateFor += delta;
        StepMusic(delta);
        StepVoice(delta);
        if (_state == FlowState.Play && _battle is { IsRunning: true, Battle: { } battle })
        {
            StepFight(battle);
        }
    }

    private void StepFight(Battle battle)
    {
        if (battle.Guard.IsUp && !_wasGuarding)
        {
            Play(Sound.GuardUp);
        }

        _wasGuarding = battle.Guard.IsUp;
        _saidLow &= battle.Vitals.Pips <= 1;
        var second = (int)Math.Ceiling(battle.TimeLeft);
        if (second < _second && second is > 0 and <= LastSeconds)
        {
            Play(Sound.Tick);
        }

        _second = second;
    }

    private void StepMusic(double delta)
    {
        var wanted = TrackList.For(_state, _battle?.Battle?.Beat ?? 1);
        if (_track != wanted)
        {
            _track = wanted;
            _deck = 1 - _deck;
            if (_crossfade < 1 && _music[_deck].Playing && _music[_deck].Stream == _tracks[(int)wanted])
            {
                // It has not gone yet: it comes back as loud as it is.
                _crossfade = 1 - _crossfade;
            }
            else
            {
                _music[_deck].Stream = _tracks[(int)wanted];
                _music[_deck].Play();
                _crossfade = 0;
            }

            Played?.Invoke(wanted.ToString().ToLowerInvariant());
        }

        if (_crossfade < 1)
        {
            _crossfade = Math.Min(1, _crossfade + delta / CrossfadeSeconds);
            // Equal power: the loudness stays the same while one goes and one comes.
            var angle = (float)_crossfade * Mathf.Pi / 2;
            _music[_deck].VolumeDb = Math.Max(SilentDb, Mathf.LinearToDb(Mathf.Sin(angle)));
            _music[1 - _deck].VolumeDb = Math.Max(SilentDb, Mathf.LinearToDb(Math.Max(0, Mathf.Cos(angle))));
            if (_crossfade >= 1)
            {
                _music[1 - _deck].Stop();
            }
        }

        var aim = _voice.Playing ? DuckDb : 0;
        var duck = Mathf.MoveToward(_duck, aim, (aim < _duck ? DuckDownPerSecond : DuckUpPerSecond) * (float)delta);
        if (!Mathf.IsEqualApprox(duck, _duck))
        {
            _duck = duck;
            AudioServer.SetBusVolumeDb(AudioServer.GetBusIndex(MusicBus), duck);
        }
    }

    private void StepVoice(double delta)
    {
        if (_now >= _answerAt)
        {
            _answerAt = double.PositiveInfinity;
            Speak(_picker.Next(_sister == SisterId.Tansy ? SisterId.Oda : SisterId.Tansy, _answer), SubtitlePlace.Answer);
        }

        _pausedFor = _state == FlowState.Play && _battle!.IsPaused ? _pausedFor + delta : 0;
        var isAlone = _pausedFor >= PauseIdleSeconds || _state == FlowState.Select && _chosen == null && _stateFor >= SelectIdleSeconds;
        if (isAlone && !_saidIdle)
        {
            Say(_state == FlowState.Play ? _sister : (SisterId)_random.Next(2), BarkKind.Idle);
        }

        _saidIdle = isAlone;
    }

    private void OnBattleEvent(BattleEvent item)
    {
        if (_battle!.Battle is not { } battle)
        {
            return;
        }

        if (SoundTable.Of(item, battle.Sister.Id) is { } sound)
        {
            Play(sound);
        }

        // Behind the logo nobody speaks.
        if (_state != FlowState.Play)
        {
            return;
        }

        switch (item.Kind)
        {
            case BattleEventKind.MultiplierChanged:
                if (item.Value > _multiplier)
                {
                    Say(_sister, BarkKind.Shoot);
                }

                _multiplier = (int)item.Value;
                break;
            case BattleEventKind.PlayerHurt when battle.Vitals.Pips <= 1 && !_saidLow:
                _saidLow = Say(_sister, BarkKind.LowHp) > 0;
                break;
            case BattleEventKind.PlayerHurt:
                Say(_sister, BarkKind.Hit);
                break;
            case BattleEventKind.PowerStarted:
                Say(_sister, (PowerKind)(int)item.Value == PowerKind.Ultimate ? BarkKind.Ultimate : BarkKind.Special);
                break;
        }
    }

    /// <summary>Returns how long the line is, or 0 when she stays silent.</summary>
    private double Say(SisterId sister, BarkKind kind) => _picker.Ask(sister, kind, _now) is { } bark
        ? Speak(bark, _state switch
        {
            FlowState.Select => sister == SisterId.Tansy ? SubtitlePlace.TansyInSelect : SubtitlePlace.OdaInSelect,
            FlowState.Results => SubtitlePlace.Results,
            _ => SubtitlePlace.Fight
        })
        : 0;

    private double Speak(Bark bark, SubtitlePlace place)
    {
        var stream = _lines[bark];
        // Without a recording the words stay long enough to be read.
        var length = stream?.GetLength() ?? 1.5;
        _voice.Stop();
        if (stream != null)
        {
            _voice.Stream = stream;
            _voice.Play();
        }

        _picker.Begin(_now, length);
        _subtitle!.Show(bark.Text, place, length);
        Played?.Invoke(bark.Path[(bark.Path.LastIndexOf('/') + 1)..]);
        return length;
    }

    private void StopVoice()
    {
        _voice.Stop();
        _subtitle!.Clear();
        _picker.Hush();
    }

    private void AddPlayers(AudioStreamPlayer[] players, StringName bus)
    {
        for (var index = 0; index < players.Length; index++)
        {
            players[index] = new AudioStreamPlayer { Name = $"{bus}{index}", Bus = bus };
            AddChild(players[index]);
        }
    }

    private void LoadFiles()
    {
        foreach (var sound in SoundTable.All)
        {
            var takes = SoundTable.TakesOf(sound);
            _sounds[(int)sound] = new AudioStream?[takes];
            _names[(int)sound] = new string[takes];
            for (var take = 0; take < takes; take++)
            {
                var path = SoundTable.PathOf(sound, take);
                _sounds[(int)sound][take] = Load(path);
                _names[(int)sound][take] = path[(path.LastIndexOf('/') + 1)..];
            }
        }

        foreach (var track in Enum.GetValues<Track>())
        {
            _tracks[(int)track] = Load(TrackList.PathOf(track));
            Loop(_tracks[(int)track]);
        }

        foreach (var bark in BarkTable.All)
        {
            _lines[bark] = Load(bark.Path);
        }

        if (_missing.Count > 0)
        {
            GD.PushWarning($"Audio: {_missing.Count} sounds are missing and stay silent: {string.Join(", ", _missing)}");
        }
    }

    private AudioStream? Load(string path)
    {
        var stream = SoundFiles.Find(path, name => ResourceLoader.Exists(name)) is { } file ? GD.Load<AudioStream>(file) : null;
        if (stream == null)
        {
            _missing.Add(path);
        }

        return stream;
    }

    private static void Loop(AudioStream? stream)
    {
        switch (stream)
        {
            case AudioStreamOggVorbis vorbis:
                vorbis.Loop = true;
                break;
            case AudioStreamMP3 mp3:
                mp3.Loop = true;
                break;
            case AudioStreamWav wave:
                wave.LoopMode = AudioStreamWav.LoopModeEnum.Forward;
                wave.LoopBegin = 0;
                wave.LoopEnd = (int)Math.Round(wave.GetLength() * wave.MixRate);
                break;
        }
    }
}
