using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class StepInputTests
{
    /// <summary>Twenty clicks of one drawn frame each, 0.3 s apart, on a screen with this many frames per second.</summary>
    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(144)]
    public void TwentyPressesAreTwentyPressesAtEveryFrameRate(int fps)
    {
        var input = new StepInput();
        var stepper = new FixedStepper(Tuning.StepSeconds, 5);
        var battle = Arena.EmptyStreet(SisterId.Tansy);
        int specials = 0, shots = 0;
        for (var frame = 0; frame < fps * 7; frame++)
        {
            var isPress = frame % (fps * 3 / 10) == 0 && frame / (fps * 3 / 10) < 20;
            input.AddFrame(default, isPress, isPress, false, isPress);
            for (var steps = stepper.Advance(1.0 / fps); steps > 0; steps--)
            {
                var taken = input.Take();
                specials += taken.SpecialPressed ? 1 : 0;
                battle.Step(Tuning.StepSeconds, taken);
                foreach (var item in battle.Events)
                {
                    shots += item.Kind is BattleEventKind.ShotFired or BattleEventKind.JarFired ? 1 : 0;
                }
            }
        }

        Assert.Equal(20, specials);
        Assert.Equal(20, shots);
    }

    [Fact]
    public void ANewFightForgetsOldPresses()
    {
        var input = new StepInput();
        input.AddFrame(default, true, false, false, true);
        input.Clear();
        Assert.Equal(default, input.Take());
    }
}
