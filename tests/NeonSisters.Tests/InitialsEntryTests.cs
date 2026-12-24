using System;
using System.Linq;
using NeonSisters.Core;
using Xunit;

namespace NeonSisters.Tests;

public class InitialsEntryTests
{
    private readonly InitialsEntry _entry = new();

    private void Type(string letters)
    {
        foreach (var letter in letters)
        {
            _entry.Choose(letter switch { '<' => InitialsEntry.BackCell, '!' => InitialsEntry.DoneCell, _ => letter - 'A' });
        }
    }

    [Fact]
    public void TheGridHoldsTheAlphabetBackAndDone()
    {
        var labels = Enumerable.Range(0, InitialsEntry.CellCount).Select(InitialsEntry.LabelOf).ToArray();
        Assert.Equal("ABCDEFGHIJKLMNOPQRSTUVWXYZ←✓", string.Concat(labels));
        Assert.Equal(28, InitialsEntry.Columns * InitialsEntry.Rows);
    }

    [Fact]
    public void EveryCellIsUnderItsOwnMiddle()
    {
        for (var cell = 0; cell < InitialsEntry.CellCount; cell++)
        {
            var row = cell / 7;
            var x = InitialsEntry.Left + (cell % 7 + 0.5) / 7 * (InitialsEntry.Right - InitialsEntry.Left);
            var y = InitialsEntry.Top + (row + 0.5) / 4 * (InitialsEntry.Bottom - InitialsEntry.Top);
            Assert.Equal(cell, InitialsEntry.CellAt(x, y));
        }
    }

    [Theory]
    [InlineData(0.14, 0.5)]
    [InlineData(0.86, 0.5)]
    [InlineData(0.5, 0.33)]
    [InlineData(0.5, 0.93)]
    public void BesideTheGridThereIsNothing(double x, double y) => Assert.Equal(HoldToConfirm.NoTarget, InitialsEntry.CellAt(x, y));

    [Fact]
    public void TheThirdLetterFinishesAfterASecond()
    {
        Type("NE");
        _entry.Step(60);
        Assert.False(_entry.IsDone);
        Type("O");
        _entry.Step(0.95);
        Assert.False(_entry.IsDone);
        _entry.Step(0.06);
        Assert.True(_entry.IsDone);
        Assert.Equal("NEO", _entry.Result);
        Type("<<X");
        Assert.Equal("NEO", _entry.Result);
    }

    [Fact]
    public void TheThirdLetterCanBeTakenBack()
    {
        Type("NEO");
        _entry.Step(0.9);
        Type("<");
        _entry.Step(5);
        Assert.False(_entry.IsDone);
        Type("W");
        _entry.Step(0.9);
        Assert.False(_entry.IsDone);
        _entry.Step(0.2);
        Assert.Equal("NEW", _entry.Result);
    }

    [Fact]
    public void AFourthLetterChangesNothing()
    {
        Type("ABCD");
        Assert.Equal("ABC", _entry.Letters);
    }

    [Fact]
    public void DoneNeedsAtLeastOneLetter()
    {
        Type("!<!");
        Assert.False(_entry.IsDone);
        Assert.Null(_entry.Result);
        Type("Q!");
        Assert.True(_entry.IsDone);
        Assert.Equal("Q", _entry.Result);
    }

    [Theory]
    [InlineData("KKK", "QLL")]
    [InlineData("FUK", "QLL")]
    [InlineData("WTF", "QLL")]
    [InlineData("ASS", "QLL")]
    [InlineData("SEX", "QLL")]
    [InlineData("KYS", "QLL")]
    [InlineData("ZEN", "ZEN")]
    [InlineData("QLL", "QLL")]
    public void UnwantedWordsAreReplaced(string typed, string expected)
    {
        Type(typed);
        Assert.Equal(expected, _entry.Result);
    }

    [Fact]
    public void AClickBesideTheGridDoesNotHoldUpTheEnd()
    {
        Type("ABC");
        for (var click = 0; click < 2; click++)
        {
            _entry.Step(0.6);
            _entry.Choose(HoldToConfirm.NoTarget);
        }

        Assert.True(_entry.IsDone);
    }

    [Fact]
    public void ALetterNeedsAFistOfNearlyHalfASecond() => Assert.Equal(0.45, InitialsEntry.HoldSeconds);

    [Fact]
    public void TheMiddleOfEveryCellLiesInIt()
    {
        for (var cell = 0; cell < InitialsEntry.CellCount; cell++)
        {
            var (x, y) = InitialsEntry.CentreOf(cell);
            Assert.Equal(cell, InitialsEntry.CellAt(x, y));
        }
    }

    [Fact]
    public void TheNextPlayerStartsWithEmptySlots()
    {
        Type("ABC");
        _entry.Step(2);
        _entry.Reset();
        Assert.Equal(("", false, null), (_entry.Letters, _entry.IsDone, _entry.Result));
        Type("ABC");
        _entry.Step(0.5);
        Assert.False(_entry.IsDone);
    }
}
