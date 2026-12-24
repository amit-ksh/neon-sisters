using System.Globalization;
using Godot;
using NeonSisters.Core;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>How the fight went.</summary>
public partial class ResultsScreen : Control
{
    private Label? _title;
    private Label? _score;
    private Label? _facts;

    public override void _Ready()
    {
        _title = GetNode<Label>("%ResultTitle");
        _score = GetNode<Label>("%ResultScore");
        _facts = GetNode<Label>("%ResultFacts");
    }

    /// <param name="result">What happened.</param>
    /// <param name="rank">Place among today's sessions, or 0 when it does not count.</param>
    public void ShowResult(SessionResult result, int rank)
    {
        _title!.Text = result.Outcome switch
        {
            SessionOutcome.Victory => "THE BELLS ARE BACK",
            SessionOutcome.KnockedOut => "KNOCKED OUT",
            _ => "SHIFT OVER"
        };
        _score!.Text = result.Score.ToString("N0", CultureInfo.InvariantCulture);
        _facts!.Text = rank > 0 ? $"{BragLine.Of(result)}   ·   {BragLine.Rank(rank)}" : BragLine.Of(result);
    }
}
