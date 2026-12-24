using System;
using System.Linq;

namespace NeonSisters.Core;

/// <summary>
/// Three letters for the board, chosen on a grid of big letters (docs/BOOTH.md section 6). The third letter finishes by
/// itself after a moment, in which it can still be taken back.
/// </summary>
public sealed class InitialsEntry
{
    public const int Columns = 7;
    public const int Rows = 4;
    public const int CellCount = Columns * Rows;
    public const int BackCell = 26;
    public const int DoneCell = 27;
    public const int Length = 3;
    public const double HoldSeconds = 0.45;
    public const double FinishSeconds = 1.0;

    /// <summary>Written instead of a word nobody wants on the board.</summary>
    public const string Replacement = "QLL";

    // The grid as shares of the screen.
    public const double Left = 0.15;
    public const double Right = 0.85;
    public const double Top = 0.34;
    public const double Bottom = 0.92;

    private static readonly string[] Unwanted =
    [
        "ANL", "ASS", "AZZ", "CNT", "COC", "COK", "CUK", "CUM", "DIC", "DIE", "DIK", "DYK", "FAG", "FCK", "FGT", "FKU", "FUC", "FUK", "FUQ",
        "HOE", "JIZ", "KKK", "KYS", "NGR", "NIG", "NGA", "PIS", "PNS", "PUS", "RAP", "SEX", "SHT", "SLT", "SUK", "TIT", "TWT", "VAG", "WTF"
    ];

    // Asked for in every drawing of the grid.
    private static readonly string[] Labels = [.. "ABCDEFGHIJKLMNOPQRSTUVWXYZ←✓".Select(static letter => letter.ToString())];

    private double _completeFor;

    /// <summary>What has been chosen so far.</summary>
    public string Letters { get; private set; } = "";
    public bool IsDone { get; private set; }

    /// <summary>What goes on the board, or null when nothing was chosen.</summary>
    public string? Result => Letters.Length == 0 ? null : Array.IndexOf(Unwanted, Letters) >= 0 ? Replacement : Letters;

    /// <summary>The cell under a point of the screen (0 to 1), or <see cref="HoldToConfirm.NoTarget"/> beside the grid.</summary>
    public static int CellAt(double x, double y)
    {
        var column = (int)Math.Floor((x - Left) / (Right - Left) * Columns);
        var row = (int)Math.Floor((y - Top) / (Bottom - Top) * Rows);
        return column is >= 0 and < Columns && row is >= 0 and < Rows ? row * Columns + column : HoldToConfirm.NoTarget;
    }

    /// <summary>The middle of a cell on the screen (0 to 1).</summary>
    public static (double X, double Y) CentreOf(int cell)
    {
        var (row, column) = Math.DivRem(cell, Columns);
        return (Left + (column + 0.5) * (Right - Left) / Columns, Top + (row + 0.5) * (Bottom - Top) / Rows);
    }

    public static string LabelOf(int cell) => Labels[cell];

    public static string LabelOf(char letter) => Labels[letter - 'A'];

    public void Reset()
    {
        Letters = "";
        IsDone = false;
        _completeFor = 0;
    }

    public void Choose(int cell)
    {
        if (IsDone)
        {
            return;
        }

        switch (cell)
        {
            case BackCell:
                Letters = Letters.Length > 0 ? Letters[..^1] : "";
                break;
            case DoneCell:
                IsDone = Letters.Length > 0;
                break;
            case >= 0 and < BackCell when Letters.Length < Length:
                Letters += LabelOf(cell);
                break;
        }
    }

    public void Step(double deltaSeconds)
    {
        _completeFor = Letters.Length == Length ? _completeFor + deltaSeconds : 0;
        IsDone |= _completeFor >= FinishSeconds;
    }
}
