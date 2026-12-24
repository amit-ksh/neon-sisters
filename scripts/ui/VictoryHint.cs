using Godot;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>
/// The victory hand beside the meter while a power is ready. The first time, and in the finale, it is large and beats,
/// because the tutorial does not teach it (docs/BOOTH.md section 3).
/// </summary>
public partial class VictoryHint : Control
{
    private const float BeatsPerSecond = 1.5f;
    private const float SmallShare = 0.62f;

    private readonly PowerHint _hint = new();
    private string _word = "";
    private PowerKind _shown = PowerKind.None;
    private double _time;

    public override void _Process(double delta)
    {
        if (IsVisibleInTree())
        {
            _time += delta;
            QueueRedraw();
        }
    }

    public void Show(Battle battle)
    {
        _hint.Step(battle.Clapper.Ready, battle.Elapsed);
        if (_shown != battle.Clapper.Ready)
        {
            _shown = battle.Clapper.Ready;
            _word = _shown == PowerKind.Ultimate ? "ULTIMATE!" : "SPECIAL!";
        }

        Visible = _shown != PowerKind.None;
    }

    public void Restart() => _hint.Reset();

    public override void _Draw()
    {
        var beat = _hint.IsLarge ? 1 + 0.10f * Mathf.Sin((float)_time * BeatsPerSecond * Mathf.Tau) : SmallShare;
        var size = Size.Y * 0.76f * beat;
        HandPictures.Draw(this, new Vector2(Size.X / 2, Size.Y - 56 - size / 2), size, HandPicture.Victory, PaintUi.Lime);
        var strip = new Vector2(Size.X / 2, Size.Y - 34);
        PaintUi.Strip(this, strip, new Vector2(Size.X, 68), PaintUi.Lime, 1);
        PaintUi.Write(this, PaintUi.Words, strip, _word, 48, PaintUi.Ink, HorizontalAlignment.Center);
    }
}
