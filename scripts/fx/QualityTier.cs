using Godot;
using NeonSisters.Core;

namespace NeonSisters.Fx;

/// <summary>Watches the speed of the picture and sets what the tier of <see cref="QualityGovernor"/> allows.</summary>
public partial class QualityTier : Node
{
    private const float LowScale = 0.6f;

    /// <summary>A frame this long means the window was hidden or the machine slept.</summary>
    private const double PauseSeconds = 1;

    private QualityGovernor? _governor;
    private ulong _lastFrame;

    public bool IsHigh => _governor?.IsHigh ?? true;

    public override void _Ready()
    {
        ProcessMode = ProcessModeEnum.Always;
        var isIntegrated = RenderingServer.GetVideoAdapterType() is RenderingDevice.DeviceType.IntegratedGpu or RenderingDevice.DeviceType.Cpu;
        _governor = new QualityGovernor(Launch.Options.Quality, isIntegrated, DisplayServer.ScreenGetRefreshRate());
        // The nodes it sets are ready only after this one.
        Callable.From(Apply).CallDeferred();
    }

    public override void _Process(double delta)
    {
        // Wall time: Godot's own is capped, and invented while a film is written.
        var now = Time.GetTicksUsec();
        var seconds = _lastFrame == 0 ? 0 : (now - _lastFrame) / 1e6;
        _lastFrame = now;
        if (seconds > PauseSeconds || OS.HasFeature("movie") || DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Minimized)
        {
            _governor!.Forget();
        }
        else if (_governor!.Step(seconds))
        {
            GD.Print("Quality: low tier, the picture was too slow.");
            Apply();
        }
    }

    private void Apply()
    {
        GetViewport().Scaling3DScale = IsHigh ? 1 : LowScale;
        GetNode<PaintStage>("%PaintStage").IsRich = IsHigh;
        GetNode<StreetSet>("%StreetSet").HasSpareLamps = IsHigh;
        GetNode<PrintFinish>("%PrintFinish").Melts = IsHigh;
    }
}
