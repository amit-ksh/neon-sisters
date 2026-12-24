using Godot;
using NeonSisters.Fx;

namespace NeonSisters.UI;

/// <summary>A row of small pictures, full ones first: health or guards (assets/ui/icons.png).</summary>
public partial class PipRow : Control
{
    private const float CellSize = 192;

    private static readonly Texture2D Sheet = PaintMaterials.Picture("ui/icons.png");

    private int _count;

    /// <summary>Cell of the full picture. The empty one is beside it.</summary>
    [Export] public int FullCell { get; set; }

    [Export] public int Most { get; set; } = 1;

    public int Count
    {
        set
        {
            if (_count != value)
            {
                _count = value;
                QueueRedraw();
            }
        }
    }

    /// <summary>From the right, so that the row ends at the edge of the screen.</summary>
    public override void _Draw()
    {
        for (var number = 0; number < Most; number++)
        {
            var place = new Rect2(Size.X - (Most - number) * Size.Y, 0, Size.Y, Size.Y);
            DrawTextureRectRegion(Sheet, place, new Rect2((FullCell + (number < _count ? 0 : 1)) * CellSize, 0, CellSize, CellSize));
        }
    }
}
