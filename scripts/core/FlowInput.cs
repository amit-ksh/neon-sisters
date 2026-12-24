namespace NeonSisters.Core;

/// <summary>What <see cref="GameFlow"/> needs to know each frame.</summary>
public readonly record struct FlowInput
{
    /// <summary>Somebody raised a palm, clicked or pressed Enter in front of the attract screen.</summary>
    public bool StartsVisit { get; init; }

    /// <summary>The player confirmed what the current screen offers.</summary>
    public bool Confirmed { get; init; }

    /// <summary>The current screen has finished by itself: tutorial done, fight over, initials complete.</summary>
    public bool ScreenDone { get; init; }

    /// <summary>How long the player has been gone, 0 while they are there.</summary>
    public double AbsentSeconds { get; init; }

    /// <summary>The hand tracker has gone silent, so nobody can say whether the player is there.</summary>
    public bool TrackerDown { get; init; }

    public bool StaffReset { get; init; }
    public bool StaffSkip { get; init; }
}
