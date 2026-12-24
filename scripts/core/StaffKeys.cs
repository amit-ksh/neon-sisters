using System;
using Godot;

namespace NeonSisters.Core;

/// <summary>Keys for the people who run the booth (docs/BOOTH.md section 7). They are not gameplay, so they bypass the Router.</summary>
public partial class StaffKeys : Node
{
    private static readonly StringName ResetAction = "staff_reset";
    private static readonly StringName SkipAction = "staff_skip";
    private static readonly StringName FullscreenAction = "fullscreen_toggle";
    private static readonly StringName ClearAction = "staff_clear";
    private static readonly StringName QuitAction = "staff_quit";
    private static readonly StringName MuteAction = "mute_toggle";

    private readonly KeyHold _clear = new(2.0);
    private readonly KeyHold _quit = new(1.0);

    /// <summary>F9: back to attract at once.</summary>
    public event Action? ResetPressed;

    /// <summary>F10: on to the next screen.</summary>
    public event Action? SkipPressed;

    /// <summary>M: sound off or on.</summary>
    public event Action? MutePressed;

    /// <summary>F8, held for 2 s: empty the score board.</summary>
    public event Action? ClearHeld;

    /// <summary>Esc, held for 1 s: close the game.</summary>
    public event Action? QuitHeld;

    public override void _Process(double delta)
    {
        if (_clear.Step(delta, Input.IsActionPressed(ClearAction)))
        {
            ClearHeld?.Invoke();
        }

        if (_quit.Step(delta, Input.IsActionPressed(QuitAction)))
        {
            QuitHeld?.Invoke();
        }
    }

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
        else if (@event.IsActionPressed(MuteAction))
        {
            MutePressed?.Invoke();
        }
        else if (@event.IsActionPressed(FullscreenAction))
        {
            var isFullscreen = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
            DisplayServer.WindowSetMode(isFullscreen ? DisplayServer.WindowMode.Windowed : DisplayServer.WindowMode.Fullscreen);
        }
    }
}
