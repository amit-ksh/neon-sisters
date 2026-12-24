namespace NeonSisters.Gameplay;

/// <summary>How quickly attacks follow each other from one second of the session on.</summary>
/// <param name="From">Second of the session.</param>
/// <param name="Gap">Shortest time between the starts of two announcements.</param>
/// <param name="FinalGap">The gap at the end of the session, if it shrinks evenly until then.</param>
public readonly record struct AttackPace(double From, double Gap, double? FinalGap = null);
