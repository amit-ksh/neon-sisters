using System.Globalization;
using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>Score, multiplier, health, guard, Clapper and time. A text is written only when its number changes.</summary>
public partial class Hud : Control
{
    private const double WobbleSeconds = 0.4;
    private const float WobblePixels = 14f;

    private BattleView? _view;
    private Label? _score;
    private Label? _multiplier;
    private Label? _pips;
    private Label? _time;
    private Label? _guard;
    private Label? _power;
    private ProgressBar? _clapper;
    private ProgressBar? _foreman;
    private Control? _midnight;
    private double _wobbleLeft;
    private float _clapperLeft;
    private int _shownScore = -1;
    private int _shownMultiplier = -1;
    private int _shownPips = -1;
    private int _shownSeconds = -1;
    private int _shownCharges = -1;
    private int _shownPower = -1;

    public override void _Ready()
    {
        _view = GetNode<BattleView>("%BattleView");
        _score = GetNode<Label>("%ScoreLabel");
        _multiplier = GetNode<Label>("%MultiplierLabel");
        _pips = GetNode<Label>("%PipsLabel");
        _time = GetNode<Label>("%TimeLabel");
        _guard = GetNode<Label>("%GuardLabel");
        _power = GetNode<Label>("%PowerLabel");
        _clapper = GetNode<ProgressBar>("%ClapperBar");
        _foreman = GetNode<ProgressBar>("%ForemanBar");
        _foreman.MaxValue = Foreman.MaximumHealth;
        _midnight = GetNode<Control>("%MidnightTint");
        _clapperLeft = _clapper.Position.X;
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

        if (HasChanged(ref _shownCharges, battle.Guard.Charges))
        {
            _guard!.Text = new string('◆', _shownCharges).PadRight(Tuning.GuardCharges, '◇');
        }

        if (HasChanged(ref _shownPower, (int)battle.Clapper.Ready))
        {
            _power!.Text = battle.Clapper.Ready switch
            {
                PowerKind.Special => "V sign: special",
                PowerKind.Ultimate => "V sign: ultimate!",
                _ => ""
            };
        }

        _clapper!.Value = battle.Clapper.Charge;
        _foreman!.Visible = battle.Foreman.State is not (ForemanState.Away or ForemanState.Down);
        _foreman.Value = battle.Foreman.Health;
        _midnight!.Visible = battle.IsMidnight;
        ShowClapperMoves(delta, battle);
    }

    /// <summary>The meter wobbles when the victory sign comes too early. In the finale the sign asks to be used.</summary>
    private void ShowClapperMoves(double delta, Battle battle)
    {
        _wobbleLeft = Mathf.Max(0, _wobbleLeft - delta);
        var share = (float)(_wobbleLeft / WobbleSeconds);
        _clapper!.Position = _clapper.Position with { X = _clapperLeft + WobblePixels * share * Mathf.Sin(share * 5f * Mathf.Pi) };
        var beat = battle.Elapsed >= Tuning.FinaleSeconds ? 0.5f + 0.5f * Mathf.Cos((float)battle.Elapsed * Mathf.Tau * 1.5f) : 1f;
        _power!.SelfModulate = new Color(1f, 1f, 1f, 0.55f + 0.45f * beat);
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
