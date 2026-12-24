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

    public void ShowResult(SessionResult result)
    {
        _title!.Text = result.Outcome switch
        {
            SessionOutcome.Victory => "THE BELLS ARE BACK",
            SessionOutcome.KnockedOut => "KNOCKED OUT",
            _ => "SHIFT OVER"
        };
        _score!.Text = result.Score.ToString("N0", CultureInfo.InvariantCulture);
        _facts!.Text = $"{result.Kills} machines   ·   longest combo {result.BestCombo}";
    }
}
