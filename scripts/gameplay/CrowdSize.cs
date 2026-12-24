namespace NeonSisters.Gameplay;

/// <summary>How many enemies there should be from one second of the session on.</summary>
/// <param name="From">Second of the session.</param>
/// <param name="Least">With fewer than this, extra clatterpails come. 0 = none do.</param>
/// <param name="Most">Whoever does not fit in waits.</param>
public readonly record struct CrowdSize(double From, int Least, int Most);
