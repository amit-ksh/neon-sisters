using System;
using NeonSisters.Gameplay;

namespace NeonSisters.Core;

/// <summary>One finished session, as it is stored (docs/BOOTH.md section 6). Nothing personal: three letters at most.</summary>
/// <param name="Score">Points, end bonuses included.</param>
/// <param name="Sister">Who fought.</param>
/// <param name="Ending">How it ended.</param>
/// <param name="At">Local date and time.</param>
/// <param name="Initials">Null when none were entered.</param>
public sealed record SessionRecord(int Score, SisterId Sister, SessionOutcome Ending, DateTime At, string? Initials = null);
