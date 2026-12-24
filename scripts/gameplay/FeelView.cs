using Godot;
using NeonSisters.Core;
using NeonSisters.Fx;

namespace NeonSisters.Gameplay;

/// <summary>
/// Drawn effects and the feel of a blow: effects, lumps, shake, hit-stop, slow motion, the red edge and the two flat
/// drawings of the biggest beats. With --calm nothing shakes and nothing fills the picture.
/// </summary>
public partial class FeelView : Node3D
{
    private const double FallSeconds = 1.2;
    private const float EdgeRise = 9f;
    private const float EdgeFall = 1.8f;
    private const float FullEdge = 0.7f;
    private const float CalmEdge = 0.45f;
    private const float TintRate = 4f;

    private readonly BigBeat _beat = new();
    private readonly bool _isCalm = Launch.Options.Calm;
    private readonly EffectSheet _sheet = new() { Name = "EffectSheet" };
    private readonly ScrapView _scrap = new() { Name = "ScrapView" };
    private BattleView? _battle;
    private BattleEffects? _effects;
    private ShakyCamera? _camera;
    private PrintFinish? _finish;
    private SisterView? _sister;
    private Battle? _fight;
    private float _edge;
    private float _edgeAim;

    public override void _Ready()
    {
        // After everything that holds up an effect in this frame.
        ProcessPriority = 10;
        AddChild(_sheet);
        AddChild(_scrap);
        _battle = GetParent<BattleView>();
        _camera = GetNode<ShakyCamera>("%Camera");
        _finish = GetNode<PrintFinish>("%PrintFinish");
        _sister = GetNode<SisterView>("%SisterView");
        _effects = new BattleEffects(_battle.Effects, _battle.Scrap);
        _battle.EventRaised += OnBattleEvent;
    }

    public override void _ExitTree()
    {
        if (_battle != null)
        {
            _battle.EventRaised -= OnBattleEvent;
        }
    }

    public override void _Process(double delta)
    {
        if (_fight != _battle!.Battle)
        {
            _fight = _battle.Battle;
            _camera!.Shake.Reset();
            _edge = _edgeAim = 0;
        }

        _beat.Step(delta);
        _finish!.Beat = _battle.IsVisibleInTree() ? _beat.Drawing : 0;
        // Real time: in a pause the picture comes to rest.
        _camera!.Step(delta);
        var isFighting = _fight != null && _battle.IsVisibleInTree();
        _edge = Mathf.MoveToward(_edge, _edgeAim, (_edgeAim > _edge ? EdgeRise : EdgeFall) * (float)delta);
        if (_edge >= _edgeAim)
        {
            _edgeAim = 0;
        }

        _finish.Hurt = isFighting ? _edge : 0;
        var isSlow = isFighting && (_fight!.IsMidnight || _battle.Pace.SlowLeft > 0);
        _finish.Slow = Mathf.MoveToward(_finish.Slow, isSlow ? 1 : 0, TintRate * (float)delta);
        _sheet.Show(_battle.Effects, _battle.GlobalBasis.Inverse() * _camera.Rest.Basis);
        _scrap.Show(_battle.Scrap);
    }

    private void OnBattleEvent(BattleEvent item)
    {
        _effects!.Note(item, _battle!.Battle!.Sister.Id, _sister!.Muzzle.ToNumerics());
        var impact = Impact.Of(item.Kind, item.Value);
        if (impact.HoldSeconds > 0)
        {
            _battle.Pace.Hold(impact.HoldSeconds);
        }

        if (!_isCalm)
        {
            _camera!.Shake.Add(impact.Trauma);
            if (impact.IsBiggest && _beat.Start())
            {
                _battle.Effects.Flashes.Spend();
            }
        }

        if (item.Kind == BattleEventKind.PlayerHurt)
        {
            _edgeAim = _isCalm ? CalmEdge : FullEdge;
            _battle.Effects.Flashes.Spend();
        }

        if (item.Kind == BattleEventKind.ForemanDefeated)
        {
            _battle.Pace.SlowDown(FallSeconds);
        }
    }
}
