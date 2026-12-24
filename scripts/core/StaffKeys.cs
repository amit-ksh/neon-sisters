using System;
using Godot;

namespace NeonSisters.Core;

/// <summary>Keys for the people who run the booth (docs/BOOTH.md section 7). They are not gameplay, so they bypass the Router.</summary>
public partial class StaffKeys : Node
{
    private static readonly StringName ResetAction = "staff_reset";
    private static readonly StringName SkipAction = "staff_skip";
    private static readonly StringName FullscreenAction = "fullscreen_toggle";

    /// <summary>F9: back to attract at once.</summary>
    public event Action? ResetPressed;

    /// <summary>F10: on to the next screen.</summary>
    public event Action? SkipPressed;

    public override void _UnhandledKeyInput(InputEvent @event)
    {
        if (@event.IsActionPressed(ResetAction))
        {
            ResetPressed?.Invoke();
        }
        else if (@event.IsActionPressed(SkipAction))
        {
            SkipPressed?.Invoke();
        }
        else if (@event.IsActionPressed(FullscreenAction))
        {
            var isFullscreen = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
            DisplayServer.WindowSetMode(isFullscreen ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
        }
    }
}
