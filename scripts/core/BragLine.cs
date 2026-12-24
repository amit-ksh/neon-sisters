using System.Globalization;

namespace NeonSisters.Core;

/// <summary>The words under the score: the best fact of a session, and its rank today (docs/BOOTH.md section 8).</summary>
public static class BragLine
{
    /// <summary>So many machines in one blow are worth telling.</summary>
    public const int ManyAtOnce = 4;

    public static string Of(SessionResult result) => result switch
    {
        { HitsTaken: 0 } => "Not a scratch!",
        { MostAtOnce: >= ManyAtOnce } => $"{result.MostAtOnce} machines in one blow!",
        { BestCombo: > 1 } => $"Longest combo: {result.BestCombo}",
        { Kills: 1 } => "1 machine scrapped",
        _ => $"{result.Kills} machines scrapped"
    };

    public static string Rank(int rank) => $"{Ordinal(rank)} today";

    public static string Ordinal(int number)
    {
        var ending = (number % 100) switch
        {
            11 or 12 or 13 => "th",
            _ => (number % 10) switch { 1 => "st", 2 => "nd", 3 => "rd", _ => "th" }
        };
        return number.ToString(CultureInfo.InvariantCulture) + ending;
    }
}
