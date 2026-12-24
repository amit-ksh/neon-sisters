using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class FixedStepperTests
{
    private const double Step = 1.0 / 60.0;

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void TenSecondsAreSixHundredStepsAtAnyFrameRate(int fps)
    {
        var stepper = new FixedStepper(Step, 5);
        var steps = 0;
        for (var frame = 0; frame < fps * 10; frame++)
        {
            steps += stepper.Advance(1.0 / fps);
            Assert.InRange(stepper.Blend, 0f, 1f);
        }

        Assert.InRange(steps, 599, 600);
    }

    [Fact]
    public void AHitchIsDroppedInsteadOfCaughtUp()
    {
        var stepper = new FixedStepper(Step, 5);
        Assert.Equal(5, stepper.Advance(3.0));
        Assert.Equal(0, stepper.Advance(Step * 0.5));
        Assert.Equal(1, stepper.Advance(Step * 0.6));
    }

    [Fact]
    public void NoTimeMeansNoStep()
    {
        var stepper = new FixedStepper(Step, 5);
        Assert.Equal(0, stepper.Advance(0));
        Assert.Equal(0, stepper.Advance(-1));
    }
}
