using System;
using System.IO;
using System.Text;
using System.Text.Json;
using Godot;

namespace NeonSisters.Core;

/// <summary>
/// Autoload "Telemetry". With --state-log=PATH it writes one JSON line every 0.1 s and one per event, so test
/// probes outside the repo can check what the game did. Does nothing without the switch.
/// </summary>
public partial class StateLogger : Node
{
    private const double SampleSeconds = 0.1;

    private readonly Action<Utf8JsonWriter> _writeInput;
    private StreamWriter? _writer;
    private InputRouter? _router;
    private double _untilSample;
    private bool _shoot;
    private bool _special;

    public StateLogger() => _writeInput = WriteInput;

    /// <summary>Lets the running screen add its own fields to each sample.</summary>
    public event Action<Utf8JsonWriter>? Sampling;

    public bool IsActive => _writer != null;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        ProcessPriority = 1000;
        var path = Launch.Options.StateLogPath;
        if (path == null)
        {
            SetProcess(false);
            return;
        }

        try
        {
            _writer = new StreamWriter(path, append: false, new UTF8Encoding(false)) { AutoFlush = true };
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            GD.PushWarning($"StateLogger: cannot write {path}: {exception.Message}");
            SetProcess(false);
            return;
        }

        _router = GetNodeOrNull<InputRouter>("/root/Router");
        if (_router != null)
        {
            _router.SourceChanged += OnSourceChanged;
        }
    }

    public override void _Process(double delta)
    {
        // Presses last one frame, so they get their own line and are remembered until the next sample.
        if (_router is { ShootPressed: true })
        {
            _shoot = true;
            Write("shoot");
        }

        if (_router is { SpecialPressed: true })
        {
            _special = true;
            Write("special");
        }

        _untilSample -= delta;
        if (_untilSample > 0)
        {
            return;
        }

        // Keeps the average rate exact; after a long hitch it starts again instead of writing a burst.
        _untilSample = Math.Max(0, _untilSample + SampleSeconds);
        Write("state", _writeInput);
        _shoot = false;
        _special = false;
    }

    public override void _ExitTree()
    {
        if (_router != null)
        {
            _router.SourceChanged -= OnSourceChanged;
        }

        _writer?.Dispose();
        _writer = null;
    }

    /// <summary>Writes one line {"t":seconds,"type":type,...}. Safe to call when logging is off.</summary>
    public void Write(string type, Action<Utf8JsonWriter>? fields = null)
    {
        if (_writer == null)
        {
            return;
        }

        using var buffer = new MemoryStream();
        using (var json = new Utf8JsonWriter(buffer))
        {
            json.WriteStartObject();
            json.WriteNumber("t", Math.Round(Time.GetTicksMsec() / 1000.0, 3));
            json.WriteString("type", type);
            fields?.Invoke(json);
            json.WriteEndObject();
        }

        _writer.WriteLine(Encoding.UTF8.GetString(buffer.GetBuffer(), 0, (int)buffer.Length));
    }

    private void WriteInput(Utf8JsonWriter json)
    {
        if (_router != null)
        {
            json.WriteString("source", _router.Source.ToString());
            json.WriteNumber("aimX", Math.Round(_router.AimNormalized.X, 4));
            json.WriteNumber("aimY", Math.Round(_router.AimNormalized.Y, 4));
            json.WriteString("gesture", _router.CurrentGesture.ToString());
            json.WriteBoolean("shootPressed", _shoot);
            json.WriteBoolean("shootHeld", _router.ShootHeld);
            json.WriteBoolean("shieldHeld", _router.ShieldHeld);
            json.WriteBoolean("specialPressed", _special);
            json.WriteBoolean("confirmHeld", _router.ConfirmHeld);
            json.WriteBoolean("present", _router.PlayerPresent);
            json.WriteNumber("absent", Math.Round(Math.Min(_router.SecondsSincePresence, 999), 2));
            json.WriteBoolean("trackerDown", _router.TrackerDown);
            json.WriteNumber("handX", Math.Round(_router.Reading.X, 4));
            json.WriteNumber("handY", Math.Round(_router.Reading.Y, 4));
            json.WriteNumber("zoneX", Math.Round(_router.Zone.CenterX, 4));
        }

        Sampling?.Invoke(json);
    }

    private void OnSourceChanged(InputSource source) => Write("source", json => json.WriteString("source", source.ToString()));
}
