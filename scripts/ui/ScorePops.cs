using System;
using System.Globalization;
using Godot;
using NeonSisters.Fx;
using NeonSisters.Gameplay;

namespace NeonSisters.UI;

/// <summary>Points that pop up where they were earned and drift away.</summary>
public partial class ScorePops : Control
{
    private const int Count = 12;
    private const float LifeSeconds = 0.85f;
    private const float PopSeconds = 0.12f;
    private const float RisePixels = 90;
    private const float SmallSize = 34;
    private const float LargeSize = 72;

    /// <summary>Points that get the largest numerals.</summary>
    private const float LargePoints = 1500;
    private const float Margin = 0.06f;

    /// <summary>Pops rise. From here on down they never reach the bar of the Foreman and the clock.</summary>
    private const float Top = 0.27f;

    /// <summary>The score and the multiplier hang lower, in the left part of the picture.</summary>
    private const float ScoreRight = 0.36f;
    private const float ScoreTop = 0.42f;

    /// <summary>The Clapper and the pips are below.</summary>
    private const float Bottom = 0.86f;

    /// <summary>The picture of the victory sign stands higher, right of the middle.</summary>
    private const float HintLeft = 0.64f;
    private const float HintRight = 0.82f;
    private const float HintBottom = 0.68f;

    private static readonly Color Cream = new("fff1cf");
    private static readonly Color Gold = new("ffc071");

    private readonly Pop[] _pops = new Pop[Count];
    private BattleView? _battle;
    private ShakyCamera? _camera;
    private Battle? _fight;
    private int _next;
    private bool _isEmpty = true;

    public override void _Ready()
    {
        _battle = GetNode<BattleView>("%BattleView");
        _camera = GetNode<ShakyCamera>("%Camera");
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
            Array.Clear(_pops);
        }

        var wasEmpty = _isEmpty;
        _isEmpty = true;
        for (var index = 0; index < Count; index++)
        {
            ref var pop = ref _pops[index];
            if (pop.Text != null)
            {
                pop.Age += (float)_battle.PictureSeconds;
                pop.Text = pop.Age < LifeSeconds ? pop.Text : null;
                _isEmpty = false;
            }
        }

        if (!wasEmpty || !_isEmpty)
        {
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        var font = GetThemeDefaultFont();
        var unit = Size.Y / 1080;
        foreach (ref readonly var pop in _pops.AsSpan())
        {
            if (pop.Text == null)
            {
                continue;
            }

            var way = pop.Age / LifeSeconds;
            var pops = pop.Age < PopSeconds ? Mathf.Lerp(0.5f, 1.25f, pop.Age / PopSeconds) : Mathf.Lerp(1.25f, 1f, Mathf.Min(1, (pop.Age - PopSeconds) / PopSeconds));
            var place = pop.Place * Size - new Vector2(0, RisePixels * unit * Mathf.Sqrt(way));
            var size = Mathf.RoundToInt(pop.Size * unit);
            var width = font.GetStringSize(pop.Text, HorizontalAlignment.Left, -1, size).X;
            var alpha = way > 0.75f ? (1 - way) * 4 : 1;
            // The size of the letters stays the same, or a picture of every size would be made.
            DrawSetTransform(place, pop.Tilt, Vector2.One * pops);
            var start = new Vector2(-width / 2, 0);
            DrawStringOutline(font, start, pop.Text, HorizontalAlignment.Left, -1, size, Mathf.RoundToInt(12 * unit), PaintMaterials.Ink with { A = alpha });
            DrawString(font, start, pop.Text, HorizontalAlignment.Left, -1, size, (pop.Size > (SmallSize + LargeSize) / 2 ? Gold : Cream) with { A = alpha });
        }

        DrawSetTransform(Vector2.Zero);
    }

    private void OnBattleEvent(BattleEvent item)
    {
        if (item.Kind != BattleEventKind.ScoreAwarded || !IsVisibleInTree())
        {
            return;
        }

        var place = _camera!.PointOf(_battle!.ToGlobal(item.Position.ToGodot())) / GetViewport().GetVisibleRect().Size;
        var top = place.X < ScoreRight ? ScoreTop : Top;
        var bottom = place.X is > HintLeft and < HintRight ? HintBottom : Bottom;
        _pops[_next] = new Pop
        {
            Text = "+" + ((int)item.Value).ToString(CultureInfo.InvariantCulture),
            Place = place.Clamp(new Vector2(Margin, top), new Vector2(1 - Margin, bottom)),
            // Four sizes are enough.
            Size = Mathf.Lerp(SmallSize, LargeSize, Mathf.Round(3 * Mathf.Sqrt(Mathf.Min(1, item.Value / LargePoints))) / 3),
            Tilt = _next % 2 == 0 ? -0.09f : 0.07f
        };
        _next = (_next + 1) % Count;
    }

    private struct Pop
    {
        public string? Text;
        public Vector2 Place;
        public float Size;
        public float Tilt;
        public float Age;
    }
}
