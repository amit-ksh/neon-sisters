using System;
using Godot;

namespace NeonSisters.Gestures;

/// <summary>
/// Autoload "Gestures". Receives hand packets from gesture/hand_server.py over UDP and keeps the newest one.
/// In the editor/dev builds it also starts the sidecar automatically (if gesture/.venv exists) and stops it on exit.
/// </summary>
public partial class GestureClient : Node
{
    private const string SidecarPython = "res://gesture/.venv/Scripts/python.exe";
    private const string SidecarScript = "res://gesture/hand_server.py";

    private readonly PacketPeerUdp _udp = new();
    private readonly HandFrame _frame = new();
    private double _lastPacketAt = double.NegativeInfinity;
    private double _rateWindowStart;
    private int _packetsInWindow;
    private int _sidecarPid = -1;

    [Export] public int Port { get; set; } = 4242;
    [Export] public double HandLostTimeoutSeconds { get; set; } = 0.25;
    [Export] public bool AutoStartSidecar { get; set; } = true;
    [Export] public bool LogPacketRate { get; set; }

    public event Action? HandUpdated;
    public event Action? HandLost;

    public HandFrame Frame => _frame;
    public HandSample PrimaryHand => _frame.Hands[0];
    public bool HasHand { get; private set; }
    public bool IsListening { get; private set; }
    public bool SidecarStarted => _sidecarPid > 0;
    public int PacketsPerSecond { get; private set; }

    public override void _Ready()
    {
        ProcessPriority = -200;
        var error = _udp.Bind(Port, "127.0.0.1");
        IsListening = error == Error.Ok;
        if (!IsListening)
        {
            GD.PushWarning($"GestureClient: cannot bind UDP port {Port} ({error}). Gestures disabled, mouse still works.");
        }

        if (AutoStartSidecar && IsListening && DisplayServer.GetName() != "headless" && OS.HasFeature("editor"))
        {
            TryStartSidecar();
        }
    }

    public override void _Process(double delta)
    {
        var now = Time.GetTicksMsec() / 1000.0;
        byte[]? newest = null;
        while (_udp.GetAvailablePacketCount() > 0)
        {
            newest = _udp.GetPacket();
            _packetsInWindow++;
        }

        if (newest != null && PacketParser.TryParse(newest, _frame))
        {
            _lastPacketAt = now;
            if (_frame.HandCount > 0)
            {
                HasHand = true;
                HandUpdated?.Invoke();
            }
            else
            {
                MarkHandLost();
            }
        }
        else if (HasHand && now - _lastPacketAt > HandLostTimeoutSeconds)
        {
            MarkHandLost();
        }

        if (now - _rateWindowStart >= 1.0)
        {
            PacketsPerSecond = _packetsInWindow;
            _packetsInWindow = 0;
            _rateWindowStart = now;
            if (LogPacketRate)
            {
                GD.Print($"GestureClient: {PacketsPerSecond} packets/s, hands={_frame.HandCount}");
            }
        }
    }

    public override void _ExitTree()
    {
        _udp.Close();
        if (_sidecarPid > 0)
        {
            OS.Kill(_sidecarPid);
            _sidecarPid = -1;
        }
    }

    private void MarkHandLost()
    {
        if (!HasHand)
        {
            return;
        }

        HasHand = false;
        HandLost?.Invoke();
    }

    private void TryStartSidecar()
    {
        var python = ProjectSettings.GlobalizePath(SidecarPython);
        var script = ProjectSettings.GlobalizePath(SidecarScript);
        if (!System.IO.File.Exists(python) || !System.IO.File.Exists(script))
        {
            GD.Print("GestureClient: sidecar not found (run gesture/setup_gesture.ps1). Start it manually or use the mouse.");
            return;
        }

        _sidecarPid = OS.CreateProcess(python, new[] { script, "--port", Port.ToString(), "--parent-pid", OS.GetProcessId().ToString() });
        GD.Print(_sidecarPid > 0 ? $"GestureClient: started hand tracking sidecar (pid {_sidecarPid})." : "GestureClient: failed to start sidecar.");
    }
}
