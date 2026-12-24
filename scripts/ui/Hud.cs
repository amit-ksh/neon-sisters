using System.Globalization;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>Score, multiplier, health, guard, Clapper and time. A text is written only when its number changes.</summary>
public partial class Hud : Control
{
    private const double WobbleSeconds = 0.4;
    private const float WobbleTurn = 0.05f;

    private BattleView? _view;
    private Battle? _battle;
    private PaperStrip? _score;
    private PaperStrip? _multiplier;
    private PaperStrip? _time;
    private PipRow? _pips;
    private PipRow? _guard;
    private VictoryHint? _power;
    private BrushMark? _clapper;
    private BrushMark? _foreman;
    private double _wobbleLeft;
    private int _shownScore = -1;
    private int _shownMultiplier = -1;
    private int _shownSeconds = -1;

    public override void _Ready()
    {
        _view = GetNode<BattleView>("%BattleView");
        _score = GetNode<PaperStrip>("%Score");
        _multiplier = GetNode<PaperStrip>("%Multiplier");
        _time = GetNode<PaperStrip>("%Time");
        _pips = GetNode<PipRow>("%Pips");
        _guard = GetNode<PipRow>("%Guards");
        _power = GetNode<VictoryHint>("%VictoryHint");
        _clapper = GetNode<BrushMark>("%Clapper");
        _foreman = GetNode<BrushMark>("%Foreman");
        _pips.Most = Tuning.MaximumPips;
        _guard.Most = Tuning.GuardCharges;
        _view.EventRaised += OnBattleEvent;
    }

    public override void _ExitTree()
    {
        if (_view != null)
        {
            _view.EventRaised -= OnBattleEvent;
        }
    }

    public override void _Process(double delta)
    {
        if (!Visible || _view!.Battle is not { } battle)
        {
            return;
        }

        if (_battle != battle)
        {
            _battle = battle;
            _wobbleLeft = 0;
            _power!.Restart();
        }

        if (HasChanged(ref _shownScore, battle.Score.Score))
        {
            _score!.Text = _shownScore.ToString("N0", CultureInfo.InvariantCulture);
        }

        if (HasChanged(ref _shownMultiplier, battle.Score.Multiplier))
        {
            _multiplier!.Text = $"×{_shownMultiplier}";
        }

        if (HasChanged(ref _shownSeconds, Mathf.CeilToInt(battle.TimeLeft)))
        {
            _time!.Text = _shownSeconds.ToString(CultureInfo.InvariantCulture);
        }

        _pips!.Count = battle.Vitals.Pips;
        _guard!.Count = battle.Guard.Charges;
        _power!.Show(battle);
        _clapper!.Amount = battle.Clapper.Charge / Clapper.Full;
        _foreman!.Visible = battle.Foreman.State is not (ForemanState.Away or ForemanState.Down);
        _foreman.Amount = battle.Foreman.Health / Foreman.MaximumHealth;
        Wobble(delta);
    }

    /// <summary>The meter shakes when the victory sign comes too early.</summary>
    private void Wobble(double delta)
    {
        _wobbleLeft = Mathf.Max(0, _wobbleLeft - delta);
        var share = (float)(_wobbleLeft / WobbleSeconds);
        _clapper!.Rotation = WobbleTurn * share * Mathf.Sin(share * 5f * Mathf.Pi);
    }

    private void OnBattleEvent(BattleEvent item)
    {
        if (item.Kind == BattleEventKind.PowerRefused)
        {
            _wobbleLeft = WobbleSeconds;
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
