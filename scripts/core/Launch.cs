using Godot;

namespace NeonSisters.Core;

/// <summary>The parsed command line of this run.</summary>
public static class Launch
{
    public static LaunchOptions Options { get; } = LaunchOptions.Parse(OS.GetCmdlineUserArgs());
}
