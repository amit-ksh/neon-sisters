using NeonSisters.Fx;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class SisterActTests
{
    private const double Frame = 1 / 60.0;

    private static void Run(SisterAct act, double seconds, bool isGuarding = false, bool isOnRail = false, SessionOutcome outcome = SessionOutcome.Running)
    {
        for (var frame = 0; frame < (int)(seconds / Frame + 0.5); frame++)
        {
            act.Step(Frame, isGuarding, isOnRail, outcome);
        }
    }

    [Fact]
    public void TheGunnerFiresAsLongAsRivetsFly()
    {
        var act = new SisterAct(SisterId.Tansy);
        Run(act, 0.2);
        Assert.Equal(SisterMood.Idle, act.Mood);
        for (var shot = 0; shot < 8; shot++)
        {
            act.Note(BattleEventKind.ShotFired, 0);
            Run(act, 0.125);
        }

        // One long burst, not eight beginnings.
        Assert.Equal(SisterMood.Attack, act.Mood);
        Assert.InRange(act.Seconds, 1.0, 1.07);
        Run(act, 0.14);
        Assert.Equal(SisterMood.Attack, act.Mood);
        Run(act, 0.1);
        Assert.Equal(SisterMood.Idle, act.Mood);
    }

    [Fact]
    public void AJarIsAnAttackAsWell()
    {
        var act = new SisterAct(SisterId.Tansy);
        act.Note(BattleEventKind.JarFired, 0);
        Run(act, 0.1);
        Assert.Equal(SisterMood.Attack, act.Mood);
    }

    [Fact]
    public void ASecondBlowHurtsAnew()
    {
        var act = new SisterAct(SisterId.Oda);
        act.Note(BattleEventKind.PlayerHurt, 1);
        Run(act, 0.3);
        act.Note(BattleEventKind.PlayerHurt, 1);
        Run(act, Frame);
        Assert.Equal(SisterMood.Hurt, act.Mood);
        Assert.InRange(act.Seconds, 0, 0.02);
        Run(act, 0.25);
        Assert.Equal(SisterMood.Hurt, act.Mood);
    }

    [Fact]
    public void EverySwingOfTheBruiserBeginsAnew()
    {
        var act = new SisterAct(SisterId.Oda);
        act.Note(BattleEventKind.SwingStarted, 0);
        Run(act, 0.9);
        Assert.Equal(SisterMood.Attack, act.Mood);
        Assert.InRange(act.Seconds, 0.85, 0.91);
        act.Note(BattleEventKind.SwingStarted, 0);
        Run(act, Frame);
        Assert.InRange(act.Seconds, 0, 0.02);
        Run(act, 1.1);
        Assert.Equal(SisterMood.Idle, act.Mood);
    }

    [Fact]
    public void AfterAShortGuardTheBellDoesNotStrikeAgain()
    {
        var act = new SisterAct(SisterId.Oda);
        act.Note(BattleEventKind.SwingStarted, 0);
        Run(act, 0.3);
        Run(act, 0.2, isGuarding: true);
        Assert.Equal(SisterMood.Guard, act.Mood);
        Run(act, Frame);
        Assert.Equal(SisterMood.Attack, act.Mood);
        Assert.InRange(act.Seconds, 0.48, 0.54);
    }

    [Fact]
    public void PainComesFirstThenTheSpecialThenTheGuard()
    {
        var act = new SisterAct(SisterId.Tansy);
        act.Note(BattleEventKind.PowerStarted, (int)PowerKind.Special);
        act.Note(BattleEventKind.PlayerHurt, 1);
        Run(act, 0.3, isGuarding: true, isOnRail: true);
        Assert.Equal(SisterMood.Hurt, act.Mood);
        Run(act, 0.1, isGuarding: true, isOnRail: true);
        Assert.Equal(SisterMood.Special, act.Mood);
        Run(act, 0.25, isGuarding: true, isOnRail: true);
        Assert.Equal(SisterMood.Guard, act.Mood);
        Run(act, 0.1, isOnRail: true);
        Assert.Equal(SisterMood.Run, act.Mood);
    }

    [Fact]
    public void AnUltimateIsNoGestureOfItsOwn()
    {
        var act = new SisterAct(SisterId.Oda);
        act.Note(BattleEventKind.PowerStarted, (int)PowerKind.Ultimate);
        Run(act, 0.1);
        Assert.Equal(SisterMood.Idle, act.Mood);
    }

    [Theory]
    [InlineData(SessionOutcome.Victory, SisterMood.Cheer)]
    [InlineData(SessionOutcome.KnockedOut, SisterMood.Defeat)]
    [InlineData(SessionOutcome.TimeUp, SisterMood.Chosen)]
    public void TheEndDecidesHowSheStands(SessionOutcome outcome, SisterMood mood)
    {
        var act = new SisterAct(SisterId.Tansy);
        act.Note(BattleEventKind.PlayerHurt, 1);
        Run(act, 0.1, isGuarding: true, outcome: outcome);
        Assert.Equal(mood, act.Mood);
        Run(act, 0.5, outcome: outcome);
        Assert.InRange(act.Seconds, 0.55, 0.61);
    }
}
