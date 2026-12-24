using Godot;
using NeonSisters.Fx;

namespace NeonSisters.Gameplay;

/// <summary>The sister who fights, seen from behind at the lower left. She aims where the player aims.</summary>
public partial class SisterView : Node3D
{
    private static readonly Vector3 Place = new(-1.6f, 0, -2.9f);

    /// <summary>How far she turns when the aim is at the edge of the street, in degrees.</summary>
    private const float MostTurn = 32;
    private const float TurnRate = 14;

    private readonly SisterModel?[] _models = new SisterModel?[2];
    private BattleView? _battle;
    private Battle? _fight;
    private SisterModel? _model;
    private SisterAct? _act;

    /// <summary>Where rivets and rings leave the weapon, in battle coordinates.</summary>
    public Vector3 Muzzle => _model == null ? Place : _battle!.ToLocal(_model.Muzzle.GlobalPosition);

    public override void _Ready()
    {
        Position = Place;
        _battle = GetParent<BattleView>();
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
            Enter(_battle.Battle);
        }

        if (_fight == null || _battle.IsPaused)
        {
            return;
        }

        var seconds = _battle.PictureSeconds;
        _act!.Step(seconds, _fight.Guard.IsUp, _fight.IsOnRail, _fight.Outcome);
        _model!.Show(_act.Mood, _act.Seconds);
        var way = _battle.AimedAt - Position;
        // She looks along +z and the street runs along −z.
        var turn = Mathf.Clamp(Mathf.RadToDeg(Mathf.Atan2(-way.X, -way.Z)), -MostTurn, MostTurn);
        _model.RotationDegrees = new Vector3(0, Mathf.Lerp(_model.RotationDegrees.Y, 180 + turn, 1 - Mathf.Exp(-TurnRate * (float)seconds)), 0);
    }

    private void Enter(Battle? fight)
    {
        _fight = fight;
        Visible = fight != null;
        if (_model != null)
        {
            _model.Visible = false;
        }

        if (fight == null)
        {
            return;
        }

        var id = fight.Sister.Id;
        if (_models[(int)id] == null)
        {
            _models[(int)id] = SisterModel.Of(id);
            AddChild(_models[(int)id]);
        }

        _model = _models[(int)id]!;
        _model.Visible = true;
        _model.RotationDegrees = new Vector3(0, 180, 0);
        _act = new SisterAct(id);
    }

    private void OnBattleEvent(BattleEvent item)
    {
        // The first events of a fight come before the first frame of this picture.
        if (_fight != _battle!.Battle)
        {
            Enter(_battle.Battle);
        }

        _act?.Note(item.Kind, item.Value);
    }
}
