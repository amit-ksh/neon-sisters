using System.Globalization;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>Score, multiplier, health and time. A text is written only when its number changes.</summary>
public partial class Hud : Control
{
    private BattleView? _view;
    private Label? _score;
    private Label? _multiplier;
    private Label? _pips;
    private Label? _time;
    private int _shownScore = -1;
    private int _shownMultiplier = -1;
    private int _shownPips = -1;
    private int _shownSeconds = -1;

    public override void _Ready()
    {
        _view = GetNode<BattleView>("%BattleView");
        _score = GetNode<Label>("%ScoreLabel");
        _multiplier = GetNode<Label>("%MultiplierLabel");
        _pips = GetNode<Label>("%PipsLabel");
        _time = GetNode<Label>("%TimeLabel");
    }

    public override void _Process(double delta)
    {
        if (_view!.Battle is not { } battle)
        {
            Hide();
            return;
        }

        Show();
        if (HasChanged(ref _shownScore, battle.Score.Score))
        {
            _score!.Text = _shownScore.ToString("N0", CultureInfo.InvariantCulture);
        }

        if (HasChanged(ref _shownMultiplier, battle.Score.Multiplier))
        {
            _multiplier!.Text = $"×{_shownMultiplier}";
        }

        if (HasChanged(ref _shownPips, battle.Vitals.Pips))
        {
            _pips!.Text = new string('●', _shownPips).PadRight(Tuning.MaximumPips, '○');
        }

        if (HasChanged(ref _shownSeconds, Mathf.CeilToInt(battle.TimeLeft)))
        {
            _time!.Text = _shownSeconds.ToString(CultureInfo.InvariantCulture);
        }
    }

    private static bool HasChanged(ref int shown, int value)
    {
        if (shown == value)
        {
            return false;
        }

        shown = value;
        return true;
    }
}
