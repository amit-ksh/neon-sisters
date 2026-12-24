namespace NeonSisters.Core;

/// <summary>The screens of a booth visit, in order (docs/BOOTH.md section 1).</summary>
public enum FlowState
{
    Attract,
    Tutorial,
    Select,
    Intro,
    Play,
    Results,
    Initials,
    Leaderboard
}
