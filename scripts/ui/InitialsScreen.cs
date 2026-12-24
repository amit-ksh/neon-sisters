using Godot;
using NeonSisters.Core;

namespace NeonSisters.UI;

/// <summary>Three slots and a grid of big letters. The one the player points at lights up.</summary>
public partial class InitialsScreen : Control
{
    private const int SlotSize = 150;
    private const int LetterSize = 78;

    private static readonly Color Panel = new(0.078f, 0.063f, 0.102f, 0.72f);
    private static readonly Color Slot = new("4b4550");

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

        DrawRect(new Rect2(Vector2.Zero, Size), Panel);
        for (var slot = 0; slot < InitialsEntry.Length; slot++)
        {
            var place = new Vector2(Size.X * 0.5f + (slot - 1) * 190, Size.Y * 0.19f);
            var isFilled = slot < _entry.Letters.Length;
            DrawLine(place + new Vector2(-70, 88), place + new Vector2(70, 88), slot == _entry.Letters.Length ? HandPictures.Lime : Slot, 10, true);
            InkText.Draw(this, place, isFilled ? InitialsEntry.LabelOf(_entry.Letters[slot]) : "", SlotSize, HandPictures.Paper, HorizontalAlignment.Center);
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
        DrawRect(new Rect2(corner + new Vector2(8, 8), size - new Vector2(16, 16)), isPointed ? HandPictures.Lime : Slot);
        InkText.Draw(this, corner + size / 2, InitialsEntry.LabelOf(cell), isPointed ? LetterSize + 18 : LetterSize, isPointed ? HandPictures.Ink : HandPictures.Paper, HorizontalAlignment.Center);
    }
}
