using System.Globalization;
using Godot;
using NeonSisters.Fx;
using NeonSisters.Gameplay;

namespace NeonSisters.Core;

/// <summary>--bench=SECONDS: a simulated player fights the Foreman again and again, then the frame times are printed and the game quits.</summary>
public partial class Bench : Node
{
    private const int FailedExitCode = 1;

    /// <summary>Shaders and pictures are loaded, and the quality tier has made up its mind.</summary>
    private const double WarmUpSeconds = 5;
    private const int MostFramesPerSecond = 400;

    private FrameTimes? _times;
    private BattleView? _battle;
    private double _warmFor;
    private ulong _lastFrame;

    public override void _Ready()
    {
        SetProcess(Launch.Options.BenchSeconds > 0);
        if (Launch.Options.BenchSeconds <= 0)
        {
            return;
        }

        _times = new FrameTimes((int)(Launch.Options.BenchSeconds * MostFramesPerSecond));
        _battle = GetNode<BattleView>("%BattleView");
        DisplayServer.WindowSetVsyncMode(DisplayServer.VSyncMode.Disabled);
    }

    public override void _Process(double delta)
    {
        // Wall time, because Godot smooths its own.
        var now = Time.GetTicksUsec();
        var seconds = _lastFrame == 0 ? 0 : (now - _lastFrame) / 1e6;
        _lastFrame = now;
        _warmFor += seconds;
        if (_warmFor < WarmUpSeconds || !_battle!.IsRunning)
        {
            return;
        }

        _times!.Add(seconds);
        if (_times.Total >= Launch.Options.BenchSeconds || _times.IsFull)
        {
            Report();
        }
    }

    private void Report()
    {
        SetProcess(false);
        var size = GetWindow().Size;
        GD.Print(string.Create(CultureInfo.InvariantCulture,
            $"BENCH {(_times!.IsGoodEnough ? "PASS" : "FAIL")} {size.X}x{size.Y} {_times.FramesPerSecond:0.0} fps, 50 % {Milliseconds(0.5):0.0} ms, 95 % {Milliseconds(0.95):0.0} ms, 99 % {Milliseconds(0.99):0.0} ms, worst {Milliseconds(1):0.0} ms, {(GetNode<QualityTier>("%QualityTier").IsHigh ? "high" : "low")} tier, {RenderingServer.GetVideoAdapterName()}"));
        GetTree().Quit(_times.IsGoodEnough ? 0 : FailedExitCode);
    }

    private double Milliseconds(double share) => _times!.Percentile(share) * 1000;
}
