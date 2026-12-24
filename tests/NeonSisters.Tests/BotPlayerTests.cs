using System;
using NeonSisters.Gameplay;
using Xunit;
using static NeonSisters.Tests.Arena;

namespace NeonSisters.Tests;

/// <summary>The simulated players are only worth something if they are as good as their numbers say (docs/GDD.md section 11).</summary>
public class BotPlayerTests
{
    [Theory]
    [InlineData("weak", 0.35, 0.60, 0.30)]
    [InlineData("Average", 0.55, 0.42, 0.60)]
    [InlineData("STRONG", 0.80, 0.28, 0.90)]
    public void TheProfilesHaveTheNumbersOfTheDesign(string name, double hits, double reaction, double guards) =>
        Assert.Equal(new BotProfile(hits, reaction, guards), BotProfile.Named(name));

    [Fact]
    public void AnUnknownNameIsNoProfile() => Assert.Null(BotProfile.Named("perfect"));

    /// <summary>A pail stands 12 m away for 95 s, ten times.</summary>
    [Theory]
    [InlineData("weak")]
    [InlineData("average")]
    [InlineData("strong")]
    public void SoManyRivetsHitAPailTwelveMetresAway(string name)
    {
        var profile = BotProfile.Named(name)!;
        var shots = 0;
        var hits = 0;
        for (var seed = 1; seed <= 10; seed++)
        {
            var battle = EmptyStreet(SisterId.Tansy, seed);
            Put(battle, 0, 12, health: 1e6f);
            var bot = new BotPlayer(profile, Eye, seed);
            Run(battle, 3, () => bot.Step(Dt, battle));
            for (var step = 0; step < 90 / Dt; step++)
            {
                battle.Step(Dt, bot.Step(Dt, battle) with { SpecialPressed = false });
                if (Count(battle, BattleEventKind.ShotFired) == 1 && Count(battle, BattleEventKind.JarFired) == 0)
                {
                    shots++;
                    hits += Count(battle, BattleEventKind.EnemyHit);
                }
            }
        }

        Assert.InRange((double)hits / shots, profile.HitShare - 0.04, profile.HitShare + 0.04);
    }

    [Theory]
    [InlineData("weak", 0.60)]
    [InlineData("average", 0.42)]
    [InlineData("strong", 0.28)]
    public void ItNeedsItsTimeToReact(string name, double seconds)
    {
        var battle = EmptyStreet(SisterId.Tansy);
        var bot = new BotPlayer(BotProfile.Named(name)!, Eye, 1);
        Assert.Equal(0, Run(battle, 2, () => bot.Step(Dt, battle))[BattleEventKind.ShotFired]);
        Put(battle, 0, 12);
        Assert.Equal(0, Run(battle, seconds - 2 * Dt, () => bot.Step(Dt, battle))[BattleEventKind.ShotFired]);
        Assert.InRange(Run(battle, 4 * Dt, () => bot.Step(Dt, battle))[BattleEventKind.ShotFired], 1, 1);
    }

    /// <summary>A pail that cannot be hurt kicks again and again.</summary>
    [Theory]
    [InlineData("weak")]
    [InlineData("average")]
    [InlineData("strong")]
    public void ItGuardsAgainstItsShareOfTheAttacks(string name)
    {
        var profile = BotProfile.Named(name)!;
        var kicks = 0;
        var guarded = 0;
        for (var seed = 1; seed <= 20; seed++)
        {
            var battle = EmptyStreet(SisterId.Tansy, seed);
            battle.Spawn(EnemyKind.Clatterpail, 3, Tuning.FrontLine)!.Health = 1e6f;
            var bot = new BotPlayer(profile, Eye, seed);
            while (battle.Elapsed < 58)
            {
                var counts = Run(battle, Dt, () => bot.Step(Dt, battle));
                kicks += counts[BattleEventKind.EnemyAttacked];
                guarded += counts[BattleEventKind.GuardBlocked] + counts[BattleEventKind.GuardPerfect];
            }
        }

        Assert.True(kicks > 200, $"{kicks} kicks");
        Assert.InRange((double)guarded / kicks, profile.GuardShare - 0.08, profile.GuardShare + 0.08);
    }

    [Fact]
    public void TheSameSeedPlaysTheSameWay()
    {
        Assert.Equal(Score(7), Score(7));
        Assert.NotEqual(Score(7), Score(8));

        static int Score(int seed)
        {
            var battle = new Battle(SisterId.Oda, 3);
            var bot = new BotPlayer(BotProfile.Average, Eye, seed);
            Run(battle, 40, () => bot.Step(Dt, battle));
            return battle.Score.Score;
        }
    }
}
