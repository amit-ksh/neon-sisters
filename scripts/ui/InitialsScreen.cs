using Godot;
using NeonSisters.Core;

namespace NeonSisters.UI;

/// <summary>Three slots and a grid of big letters. The one the player points at is clean and larger; the ring round it is lime.</summary>
public partial class InitialsScreen : Control
{
    private const int SlotSize = 142;
    private const int LetterSize = 84;

    private InitialsEntry? _entry;
    private int _pointed = HoldToConfirm.NoTarget;
    private string _shown = "";

    public void Open(InitialsEntry entry) => _entry = entry;

    /// <summary>Draws anew only when something has changed.</summary>
    public void PointAt(int cell)
    {
        if (_pointed != cell || _shown != _entry!.Letters)
        {
            _pointed = cell;
            _shown = _entry!.Letters;
            QueueRedraw();
        }
    }

    public override void _Draw()
    {
        if (_entry == null)
        {
            return;
        }

        DrawRect(new Rect2(Vector2.Zero, Size), PaintUi.Shade);
        for (var slot = 0; slot < InitialsEntry.Length; slot++)
        {
            var place = new Vector2(Size.X * 0.5f + (slot - 1) * 190, Size.Y * 0.19f);
            var isFilled = slot < _entry.Letters.Length;
            PaintUi.Strip(this, place, new Vector2(180, 220), slot == _entry.Letters.Length ? PaintUi.Lime : isFilled ? PaintUi.Paper : PaintUi.OldPaper, slot);
            PaintUi.Write(this, PaintUi.Numbers, place, isFilled ? InitialsEntry.LabelOf(_entry.Letters[slot]) : "", SlotSize, PaintUi.Ink, HorizontalAlignment.Center);
        }

        for (var cell = 0; cell < InitialsEntry.CellCount; cell++)
        {
            DrawCell(cell);
        }
    }

    private void DrawCell(int cell)
    {
        var column = cell % InitialsEntry.Columns;
        var row = cell / InitialsEntry.Columns;
        var size = new Vector2(
            (float)(InitialsEntry.Right - InitialsEntry.Left) / InitialsEntry.Columns * Size.X,
            (float)(InitialsEntry.Bottom - InitialsEntry.Top) / InitialsEntry.Rows * Size.Y);
        var corner = new Vector2((float)InitialsEntry.Left * Size.X, (float)InitialsEntry.Top * Size.Y)
            + size * new Vector2(column, row);
        var isPointed = cell == _pointed;
        PaintUi.Strip(this, new Rect2(corner + new Vector2(5, 5), size - new Vector2(10, 10)), isPointed ? PaintUi.Paper : PaintUi.OldPaper, cell);
        var middle = corner + size / 2;
        var scale = isPointed ? 1.24f : 1f;
        switch (cell)
        {
            case InitialsEntry.BackCell:
                DrawSign(middle, scale, new Vector2(40, 0), new Vector2(-36, 0));
                DrawSign(middle, scale, new Vector2(-8, -28), new Vector2(-38, 0), new Vector2(-8, 28));
                break;
            case InitialsEntry.DoneCell:
                DrawSign(middle, scale, new Vector2(-36, 2), new Vector2(-10, 28), new Vector2(36, -30));
                break;
            default:
                PaintUi.Write(this, PaintUi.Words, middle, InitialsEntry.LabelOf(cell), (int)(LetterSize * scale), PaintUi.Ink, HorizontalAlignment.Center);
                break;
        }
    }

    /// <summary>The arrow and the tick are in none of our fonts.</summary>
    private void DrawSign(Vector2 middle, float scale, params Vector2[] points)
    {
        for (var point = 0; point < points.Length; point++)
        {
            points[point] = middle + points[point] * scale;
            DrawCircle(points[point], 6.5f * scale, PaintUi.Ink);
        }

        DrawPolyline(points, PaintUi.Ink, 13 * scale, true);
    }
}
