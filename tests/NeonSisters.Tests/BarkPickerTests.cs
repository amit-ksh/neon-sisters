using System;
using System.Linq;
using NeonSisters.Audio;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class BarkPickerTests
{
    private readonly BarkPicker _picker = new(new Random(5));

    [Fact]
    public void OneVoiceAtATimeWithFourSecondsBetween()
    {
        Assert.NotNull(_picker.Ask(SisterId.Oda, BarkKind.Hit, 10));
        _picker.Begin(10, 1.5);
        Assert.Null(_picker.Ask(SisterId.Oda, BarkKind.Hit, 11));
        Assert.Null(_picker.Ask(SisterId.Oda, BarkKind.LowHp, 15.4));
        Assert.NotNull(_picker.Ask(SisterId.Oda, BarkKind.Hit, 15.5));
    }

    [Theory]
    [InlineData(BarkKind.Special, true)]
    [InlineData(BarkKind.Ultimate, true)]
    [InlineData(BarkKind.Win, true)]
    [InlineData(BarkKind.Lose, true)]
    [InlineData(BarkKind.Start, false)]
    [InlineData(BarkKind.LowHp, false)]
    [InlineData(BarkKind.Idle, false)]
    public void OnlyBigMomentsInterrupt(BarkKind kind, bool isSaid)
    {
        _picker.Begin(0, 2);
        Assert.Equal(isSaid, _picker.Ask(SisterId.Tansy, kind, 1) != null);
    }

    [Theory]
    [InlineData(1.9, false)]
    [InlineData(2.0, true)]
    public void TheGreetingOnlyWaitsUntilNobodySpeaks(double now, bool isSaid)
    {
        _picker.Begin(0, 2);
        Assert.Equal(isSaid, _picker.Ask(SisterId.Tansy, BarkKind.Start, now) != null);
    }

    [Fact]
    public void AVisitorHearsEverySelectLineOnceAndTheNextOneToo()
    {
        for (var visit = 0; visit < 20; visit++)
        {
            _picker.AwaitVisitor();
            // Every visitor listens to a different number of lines.
            var lines = Enumerable.Range(0, 1 + visit % 5).Select(_ => _picker.Ask(SisterId.Oda, BarkKind.Select, 0)?.Number).ToArray();
            var said = lines.OfType<int>().ToArray();
            Assert.Equal(Math.Min(lines.Length, BarkTable.LinesPerKind), said.Length);
            Assert.Equal(said.Length, said.Distinct().Count());
        }
    }

    [Fact]
    public void ALineThatWasCutOffDoesNotCount()
    {
        _picker.Begin(0, 2);
        _picker.Hush();
        Assert.NotNull(_picker.Ask(SisterId.Tansy, BarkKind.Select, 0.1));
    }

    [Fact]
    public void AllLinesOfAKindComeOnceBeforeOneComesAgainAndNeverTwiceInARow()
    {
        var numbers = Enumerable.Range(0, 300).Select(_ => _picker.Next(SisterId.Tansy, BarkKind.Hit).Number).ToArray();
        Assert.All(numbers.Chunk(BarkTable.LinesPerKind), round => Assert.Equal([1, 2, 3], round.Order()));
        Assert.All(numbers.Zip(numbers.Skip(1)), pair => Assert.NotEqual(pair.First, pair.Second));
    }

    [Fact]
    public void AQuarterOfTheStepsIsWorthAWord()
    {
        var said = Enumerable.Range(0, 4000).Count(_ => _picker.Ask(SisterId.Oda, BarkKind.Shoot, 0) != null);
        Assert.InRange(said, 900, 1100);
    }

    [Fact]
    public void EachSisterSaysHerOwnLines()
    {
        Assert.All(Enum.GetValues<BarkKind>(), kind => Assert.All(Enum.GetValues<SisterId>(), sister =>
        {
            var bark = _picker.Next(sister, kind);
            Assert.Equal((sister, kind), (bark.Sister, bark.Kind));
        }));
        Assert.Equal("res://assets/audio/voice/oda/oda_lowhp_02", BarkTable.Of(SisterId.Oda, BarkKind.LowHp)[1].Path);
    }
}
