using System;
using NeonSisters.Core;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class SisterPickerTests
{
    [Fact]
    public void AHandRestingInTheMiddleChoosesNobody()
    {
        var picker = new SisterPicker();
        for (var frame = 0; frame < 600; frame++)
        {
            Assert.False(picker.Update(0.5 + 0.07 * Math.Sin(frame)));
        }

        Assert.Null(picker.Chosen);
    }

    [Theory]
    [InlineData(0.43, null)]
    [InlineData(0.41, SisterId.Tansy)]
    [InlineData(0.57, null)]
    [InlineData(0.59, SisterId.Oda)]
    public void TheMiddleSixteenPercentBelongToNobody(double aimX, SisterId? expected)
    {
        var picker = new SisterPicker();
        picker.Update(aimX);
        Assert.Equal(expected, picker.Chosen);
    }

    [Fact]
    public void AChosenSisterStaysUntilTheAimIsClearlyOnTheOtherSide()
    {
        var picker = new SisterPicker();
        Assert.True(picker.Update(0.2));
        for (var frame = 0; frame < 600; frame++)
        {
            Assert.False(picker.Update(0.5 + 0.07 * Math.Sin(frame)));
            Assert.Equal(SisterId.Tansy, picker.Chosen);
        }

        Assert.True(picker.Update(0.59));
        Assert.Equal(SisterId.Oda, picker.Chosen);
    }

    [Theory]
    [InlineData(0.2, 9, 0, SisterId.Tansy)]
    [InlineData(0.5, 2, 2, SisterId.Tansy)]
    [InlineData(0.5, 3, 2, SisterId.Oda)]
    [InlineData(0.5, 1, 2, SisterId.Tansy)]
    public void WhenTimeIsUpTheLastChoiceOrTheOneWhoPlayedLessGoes(double aimX, int tansyPlays, int odaPlays, SisterId expected)
    {
        var picker = new SisterPicker();
        picker.Update(aimX);
        Assert.Equal(expected, picker.ChosenOr(tansyPlays, odaPlays));
        picker.Reset();
        Assert.Null(picker.Chosen);
    }

    [Theory]
    [InlineData(0.425, null)]
    [InlineData(0.415, SisterId.Tansy)]
    [InlineData(0.575, null)]
    [InlineData(0.585, SisterId.Oda)]
    public void TheMiddleIsEightHundredthsWideOnEachSide(double aim, SisterId? chosen)
    {
        var picker = new SisterPicker();
        picker.Update(aim);
        Assert.Equal(chosen, picker.Chosen);
    }
}
