using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>
/// The two sisters in front of the street, seen by a camera of their own: both of them to choose from, or the one who
/// fights, beside her name and later beside her result.
/// </summary>
public partial class SisterStage : Node3D
{
    private const float Distance = 2.75f;
    private const float Apart = 1.08f;
    private const float StepsForward = 0.3f;
    private const float CameraHeight = 0.98f;
    private const float Fades = 9;
    private const float Bright = 1.1f;
    private const float Dim = 0.12f;

    private readonly SisterModel[] _models = new SisterModel[2];
    private readonly OmniLight3D[] _lamps = new OmniLight3D[2];
    private readonly SisterMood[] _moods = new SisterMood[2];
    private readonly double[] _seconds = new double[2];
    private readonly Camera3D _camera = new() { Name = "StageCamera", Fov = 50, Far = 200, Position = new Vector3(0, CameraHeight, 0) };

    /// <summary>The camera of the fight, which takes over again when the stage is empty.</summary>
    [Export] public Camera3D? StreetCamera { get; set; }

    public override void _Ready()
    {
        AddChild(_camera);
        for (var index = 0; index < _models.Length; index++)
        {
            _models[index] = SisterModel.Of((SisterId)index);
            AddChild(_models[index]);
            _lamps[index] = new OmniLight3D
            {
                Name = $"Lamp{index}", LightColor = new Color(index == 0 ? "ffc98a" : "cfe6d8"), OmniRange = 3.4f, ShadowEnabled = false
            };
            AddChild(_lamps[index]);
        }

        Close();
    }

    /// <summary>Both sisters, for the select screen.</summary>
    public void OpenForChoice()
    {
        for (var index = 0; index < _models.Length; index++)
        {
            Stand(index, (index == 0 ? -1 : 1) * Apart);
        }

        Open();
    }

    /// <summary>One sister at the left: before her fight beside her name, after it beside her result.</summary>
    public void OpenFor(SisterId sister, SisterMood mood)
    {
        for (var index = 0; index < _models.Length; index++)
        {
            Stand(index, -Apart - 0.12f);
            _models[index].Visible = _lamps[index].Visible = index == (int)sister;
        }

        Act((int)sister, mood);
        _lamps[(int)sister].LightEnergy = Bright;
        Open();
    }

    public void Close()
    {
        Visible = false;
        SetProcess(false);
        StreetCamera?.MakeCurrent();
    }

    /// <summary>The player points at her: she leans forward into her light.</summary>
    public void Choose(SisterId? sister)
    {
        for (var index = 0; index < _models.Length; index++)
        {
            Act(index, sister == (SisterId)index ? SisterMood.Chosen : SisterMood.Idle);
        }
    }

    public override void _Process(double delta)
    {
        var share = 1 - Mathf.Exp(-Fades * (float)delta);
        for (var index = 0; index < _models.Length; index++)
        {
            _seconds[index] += delta;
            _models[index].Show(_moods[index], _seconds[index]);
            var isChosen = _moods[index] != SisterMood.Idle;
            _lamps[index].LightEnergy = Mathf.Lerp(_lamps[index].LightEnergy, isChosen ? Bright : Dim, share);
            var place = _models[index].Position;
            _models[index].Position = place with { Z = Mathf.Lerp(place.Z, -Distance + (_moods[index] == SisterMood.Chosen ? StepsForward : 0), share) };
        }
    }

    private void Open()
    {
        Visible = true;
        SetProcess(true);
        _camera.MakeCurrent();
    }

    private void Stand(int index, float x)
    {
        _models[index].Visible = _lamps[index].Visible = true;
        _models[index].Position = new Vector3(x, 0, -Distance);
        // Both look a little to the middle.
        _models[index].RotationDegrees = new Vector3(0, -x * 13, 0);
        _lamps[index].Position = new Vector3(x + (index == 0 ? -0.7f : 0.7f), 2.15f, -Distance + 1.25f);
        _lamps[index].LightEnergy = Dim;
        _moods[index] = SisterMood.Idle;
        // They do not breathe together.
        _seconds[index] = index * 0.4;
    }

    private void Act(int index, SisterMood mood)
    {
        if (_moods[index] != mood)
        {
            _moods[index] = mood;
            _seconds[index] = 0;
        }
    }
}
