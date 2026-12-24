using System;
using System.Globalization;
using System.IO;
using Godot;
using NeonSisters.Core;

namespace NeonSisters.Gestures;

/// <summary>
/// Autoload "Gestures". Receives hand packets from gesture/hand_server.py over UDP and passes every good one on.
/// Also starts that program (if gesture/.venv exists), starts it again when it stops, and ends it on exit.
/// </summary>
public partial class GestureClient : Node
{
    private const string TrackerPython = "res://gesture/.venv/Scripts/python.exe";
    private const string TrackerScript = "res://gesture/hand_server.py";
    private const string ManualHint = "Start it by hand with gesture/run_gesture.ps1, or use the mouse.";

    private readonly PacketPeerUdp _udp = new();
    private readonly RestartPolicy _restarts = new();
    private readonly PacketRate _rate = new();
    private readonly SenderLock _sender = new();
    private readonly Func<bool> _isTrackerRunning;
    private HandFrame _spare = new();
    private int _trackerPid = -1;
    private bool _managesTracker;
    private bool _hasWarned;

    public GestureClient() => _isTrackerRunning = () => _trackerPid > 0 && OS.IsProcessRunning(_trackerPid);

    [Export] public int Port { get; set; } = LaunchOptions.DefaultPort;
    [Export] public bool AutoStartSidecar { get; set; } = true;

    /// <summary>A good packet has arrived. The frame is only valid until the next one.</summary>
    public event Action<HandFrame>? FrameReceived;

    /// <summary>The newest good packet.</summary>
    public HandFrame Frame { get; private set; } = new();

    public bool IsListening { get; private set; }

    /// <summary>True while the tracker program that this game started is running.</summary>
    public bool OwnTrackerRunning { get; private set; }

    /// <summary>Infinite before the first packet.</summary>
    public double SecondsSincePacket { get; private set; } = double.PositiveInfinity;

    public int PacketsPerSecond => _rate.PerSecond;

    /// <summary>The camera is so slow that aiming suffers, usually because of too little light.</summary>
    public bool IsRateLow => _rate.IsLow;

    public override void _Ready()
    {
        ProcessPriority = -200;
        ProcessMode = ProcessModeEnum.Always;
        Port = Launch.Options.Port;
        var error = _udp.Bind(Port, "127.0.0.1");
        IsListening = error == Error.Ok;
        if (!IsListening)
        {
            GD.PushWarning($"GestureClient: cannot bind UDP port {Port} ({error}). Gestures disabled, mouse still works.");
        }

        _managesTracker = AutoStartSidecar && IsListening && !Launch.Options.NoSidecar
            && DisplayServer.GetName() != "headless" && OS.HasFeature("editor") && HasTracker();
    }

    public override void _Process(double delta)
    {
        SecondsSincePacket += delta;
        _sender.Update(delta);
        while (_udp.GetAvailablePacketCount() > 0)
        {
            // Every datagram is judged by itself: rubbish must not hide the good packet before or after it.
            if (!PacketParser.TryParse(_udp.GetPacket(), _spare) || !_sender.Accepts(_udp.GetPacketPort()))
            {
                continue;
            }

            (Frame, _spare) = (_spare, Frame);
            SecondsSincePacket = 0;
            _rate.Add();
            _restarts.PacketArrived();
            FrameReceived?.Invoke(Frame);
        }

        _rate.Update(delta);
        if (_managesTracker)
        {
            KeepTrackerAlive(delta);
        }
    }

    public override void _ExitTree()
    {
        _udp.Close();
        StopTracker();
    }

    private static bool HasTracker()
    {
        if (File.Exists(ProjectSettings.GlobalizePath(TrackerPython)) && File.Exists(ProjectSettings.GlobalizePath(TrackerScript)))
        {
            return true;
        }

        GD.Print($"GestureClient: hand tracker not installed (run gesture/setup_gesture.ps1). {ManualHint}");
        return false;
    }

    private void KeepTrackerAlive(double delta)
    {
        switch (_restarts.Update(delta, _isTrackerRunning))
        {
            case RestartAction.Start:
                StartTracker();
                break;
            case RestartAction.Stop:
                StopTracker();
                break;
        }

        if (SecondsSincePacket <= 0)
        {
            _hasWarned = false;
        }

        if (OwnTrackerRunning && !_isTrackerRunning())
        {
            OwnTrackerRunning = false;
            WarnOnce($"hand tracker stopped (exit code {OS.GetProcessExitCode(_trackerPid)}). It is started again until it works.");
        }
    }

    private void StartTracker()
    {
        _trackerPid = OS.CreateProcess(
            ProjectSettings.GlobalizePath(TrackerPython),
            [
                ProjectSettings.GlobalizePath(TrackerScript),
                "--port", Port.ToString(CultureInfo.InvariantCulture),
                "--parent-pid", OS.GetProcessId().ToString(CultureInfo.InvariantCulture)
            ]);
        OwnTrackerRunning = _trackerPid > 0;
        if (!OwnTrackerRunning)
        {
            WarnOnce("the hand tracker cannot be started.");
        }
        else if (!_hasWarned)
        {
            GD.Print($"GestureClient: started the hand tracker (pid {_trackerPid}).");
        }
    }

    private void StopTracker()
    {
        if (OwnTrackerRunning)
        {
            OS.Kill(_trackerPid);
        }
    }

    /// <summary>One line per outage, not one per try.</summary>
    private void WarnOnce(string message)
    {
        if (!_hasWarned)
        {
            GD.PushWarning($"GestureClient: {message} {ManualHint}");
        }

        _hasWarned = true;
    }
}
