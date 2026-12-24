using System;
using System.Collections.Generic;
using System.Numerics;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class BattleTests
{
    private const double Dt = Tuning.StepSeconds;
    private static readonly Vector3 Eye = new(0, 2.2f, 0);

    private static BattleInput AimAt(Vector3 target, bool attack = true, bool guard = false) =>
        new(AimRay.Toward(Eye, target), attack, guard, false);

    private static BattleInput Idle => AimAt(Eye + Vector3.UnitY, attack: false);
    private static BattleInput FireIntoTheAir => AimAt(Eye + Vector3.UnitY);

    /// <summary>Runs the battle and returns how often each kind of event came.</summary>
    private static Dictionary<BattleEventKind, int> Run(Battle battle, double seconds, Func<BattleInput> input)
    {
        var counts = new Dictionary<BattleEventKind, int>();
        foreach (var kind in Enum.GetValues<BattleEventKind>())
        {
            counts[kind] = 0;
        }

        for (var step = 0; step < Math.Round(seconds / Dt); step++)
        {
            battle.Step(Dt, input());
            foreach (var item in battle.Events)
            {
                counts[item.Kind]++;
            }
        }

        return counts;
    }

    /// <summary>A clatterpail that stands still at a place of our choice.</summary>
    private static Enemy Put(Battle battle, float x, float distance, float health = 2f, float armour = 0f)
    {
        var enemy = battle.Spawn(EnemyKind.Clatterpail, 3, distance)!;
        enemy.Stats = enemy.Stats with { Speed = 0f, WeaveMetres = 0f, HopMetres = 0f };
        enemy.Health = health;
        enemy.Armour = armour;
        enemy.Position = new Vector3(x, enemy.Stats.CentreHeight, -distance);
        enemy.PreviousPosition = enemy.Position;
        enemy.Enter(EnemyState.Recover);
        enemy.StateSeconds = -999;
        return enemy;
    }

    /// <summary>Fills every slot with enemies that never do anything, so nobody else comes.</summary>
    private static void Crowd(Battle battle)
    {
        foreach (var _ in battle.Enemies)
        {
            Put(battle, 0, 500);
        }
    }

    [Fact]
    public void TansyFiresEightTimesASecond() =>
        Assert.Equal(32, Run(new Battle(SisterId.Tansy, 1), 4 - Dt, () => FireIntoTheAir)[BattleEventKind.ShotFired]);

    [Fact]
    public void OdaSwingsEveryEightTenthsAndTheRingLandsATenthLater()
    {
        var battle = new Battle(SisterId.Oda, 1);
        battle.Step(Dt, FireIntoTheAir);
        Assert.Equal(BattleEventKind.SwingStarted, battle.Events[0].Kind);
        Assert.Equal(0, Run(battle, 0.08, () => FireIntoTheAir)[BattleEventKind.SwingLanded]);
        Assert.Equal(1, Run(battle, 0.05, () => FireIntoTheAir)[BattleEventKind.SwingLanded]);
        // Swings start at 0.0, 0.8, 1.6, 2.4 and 3.2 s.
        Assert.Equal(4, Run(new Battle(SisterId.Oda, 1), 3.19, () => FireIntoTheAir)[BattleEventKind.SwingStarted]);
        Assert.Equal(5, Run(new Battle(SisterId.Oda, 1), 3.25, () => FireIntoTheAir)[BattleEventKind.SwingStarted]);
    }

    [Fact]
    public void AClatterpailIsWhatTheDesignSays()
    {
        var enemy = new Battle(SisterId.Tansy, 1).Spawn(EnemyKind.Clatterpail, 2, 22)!;
        Assert.Equal((2f, 0f, 0.35f, 0.45f), (enemy.Health, enemy.Armour, enemy.Stats.Radius, enemy.Stats.CentreHeight));
        Assert.Equal((5f, 1, 1.0, 100), (enemy.Stats.Speed, enemy.Stats.AttackPips, enemy.Stats.TelegraphSeconds, enemy.Stats.Points));
    }

    [Fact]
    public void GuardStopsTheAttack() =>
        Assert.Equal(0, Run(new Battle(SisterId.Tansy, 1), 1, () => AimAt(Vector3.Zero, true, true))[BattleEventKind.ShotFired]);

    /// <summary>A short fist while the weapon is not ready yet, then the palm: open is safe.</summary>
    [Theory]
    [InlineData(SisterId.Tansy, 0.08)]
    [InlineData(SisterId.Oda, 0.65)]
    public void AnAttackNeverStartsBehindTheGuard(SisterId sister, double secondFist)
    {
        var battle = new Battle(sister, 1);
        var kind = sister == SisterId.Tansy ? BattleEventKind.ShotFired : BattleEventKind.SwingStarted;
        Run(battle, 0.03, () => FireIntoTheAir);
        Run(battle, secondFist - 0.03, () => Idle);
        Assert.Equal(0, Run(battle, 0.02, () => FireIntoTheAir)[kind]);
        Assert.Equal(0, Run(battle, 0.5, () => AimAt(Vector3.Zero, false, true))[kind]);
    }

    [Theory]
    [InlineData(11f, 10f)]
    [InlineData(11.1f, 5f)]
    [InlineData(20f, 5f)]
    [InlineData(20.1f, 2.5f)]
    public void OdaHitsHarderUpClose(float distance, float expected)
    {
        var battle = new Battle(SisterId.Oda, 1);
        var enemy = Put(battle, 0.6f, distance, health: 50);
        Run(battle, 0.2, () => AimAt(enemy.Position));
        Assert.Equal(50 - expected, enemy.Health, 3);
    }

    [Theory]
    [InlineData(SisterId.Tansy, 0.25f, 6f)]
    [InlineData(SisterId.Oda, 5f, 3f)] // Close range: 5 x 2, half of it gets through.
    public void ArmourTakesMostOfADamage(SisterId sister, float damage, float armourLeft)
    {
        var battle = new Battle(sister, 1);
        var enemy = Put(battle, 0.6f, 9, health: 50, armour: 6);
        Run(battle, 0.12, () => AimAt(enemy.Position));
        Assert.Equal(50 - damage, enemy.Health, 3);
        Assert.Equal(armourLeft, enemy.Armour, 3);
    }

    [Fact]
    public void OneSwingHitsEveryEnemyUnderTheRing()
    {
        var battle = new Battle(SisterId.Oda, 1);
        // The ring reaches 1.7 m plus the radius of 0.35 m.
        var atTheEdge = Put(battle, -2.0f, 10);
        var behind = Put(battle, 1.5f, 13);
        var outside = Put(battle, 2.08f, 10);
        Assert.Equal(1, Run(battle, 0.2, () => AimAt(new Vector3(0, 0.45f, -10)))[BattleEventKind.SwingLanded]);
        Assert.False(atTheEdge.IsActive);
        Assert.False(behind.IsActive);
        Assert.Equal(2f, outside.Health);
    }

    [Fact]
    public void ARivetHitsOnlyTheNearestEnemyInLine()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        var far = Put(battle, 0.6f, 16);
        var near = Put(battle, 0.6f, 9);
        near.Position = AimRay.Toward(Eye, far.Position).At(9);
        battle.Step(Dt, AimAt(far.Position));
        Assert.Equal(1f, near.Health);
        Assert.Equal(2f, far.Health);
    }

    [Theory]
    [InlineData(0.78f, true)] // Radius 0.35 m plus 0.45 m of help.
    [InlineData(0.82f, false)]
    public void AimAssistForgivesASmallMiss(float miss, bool hits)
    {
        var battle = new Battle(SisterId.Tansy, 1);
        var enemy = Put(battle, 0f, 12);
        battle.Step(Dt, AimAt(enemy.Position + new Vector3(miss, 0, 0)));
        Assert.Equal(hits, enemy.Health < 2f);
    }

    [Fact]
    public void ClatterpailRunsInAnnouncesForASecondAndHitsOnce()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        var enemy = battle.Spawn(EnemyKind.Clatterpail, 2, 11)!;
        var started = 0.0;
        while (enemy.State != EnemyState.Telegraph)
        {
            battle.Step(Dt, Idle);
            Assert.True(battle.Elapsed < 1.1, "5 m at 5 m/s");
            started = battle.Elapsed;
        }

        Assert.InRange(started, 0.95, 1.1);
        Assert.Equal(Lanes.X(2, Tuning.FrontLine), enemy.Position.X, 3);
        Assert.Equal(Tuning.FrontLine, enemy.Distance, 3);
        for (var pips = Tuning.MaximumPips - 1; pips >= Tuning.MaximumPips - 2; pips--)
        {
            // It rests for 1.6 s, then announces the next kick.
            Assert.Equal(0, Run(battle, started + 1.0 - battle.Elapsed - 0.05, () => Idle)[BattleEventKind.EnemyAttacked]);
            Assert.Equal(1, Run(battle, 0.1, () => Idle)[BattleEventKind.EnemyAttacked]);
            Assert.Equal(pips, battle.Vitals.Pips);
            started += 1.0 + 1.6;
        }
    }

    [Fact]
    public void AtMostTwoEnemiesAnnounceAtTheSameTime()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        for (var lane = 1; lane <= Lanes.Count; lane++)
        {
            battle.Spawn(EnemyKind.Clatterpail, lane, 7);
        }

        var most = 0;
        for (var step = 0; step < 600; step++)
        {
            battle.Step(Dt, Idle);
            var now = 0;
            foreach (var enemy in battle.Enemies)
            {
                now += enemy.State == EnemyState.Telegraph ? 1 : 0;
            }

            most = Math.Max(most, now);
        }

        Assert.Equal(2, most);
    }

    [Fact]
    public void TheSafetyNetHoldsForSixtySecondsAndNotLonger()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        Run(battle, 59.9, () => Idle);
        Assert.Equal(1, battle.Vitals.Pips);
        Assert.Equal(SessionOutcome.Running, battle.Outcome);
        Assert.Equal(1, Run(battle, 20, () => Idle)[BattleEventKind.SessionEnded]);
        Assert.Equal(SessionOutcome.KnockedOut, battle.Outcome);
        Assert.InRange(battle.Elapsed, 60, 70);
    }

    [Theory]
    [InlineData(59.9, SessionOutcome.Running)]
    [InlineData(60.1, SessionOutcome.KnockedOut)]
    public void TheLastPipCanBeLostOnlyFromSecondSixtyOn(double second, SessionOutcome expected)
    {
        var battle = new Battle(SisterId.Tansy, 1);
        Crowd(battle);
        battle.Vitals.Hurt(Tuning.MaximumPips - 1, false);
        Run(battle, second - 1.0 - Dt / 2, () => Idle);
        var enemy = battle.Enemies[0];
        enemy.Position = new Vector3(0, 0.45f, -Tuning.FrontLine);
        enemy.Enter(EnemyState.Telegraph);
        var counts = Run(battle, 1.0 + 1.5 * Dt, () => Idle);
        Assert.Equal(1, counts[BattleEventKind.PlayerHurt]);
        Assert.Equal(expected, battle.Outcome);
    }

    [Fact]
    public void AHitThatDoesNotKillKeepsTheComboAlive()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        Crowd(battle);
        battle.Score.AwardCombo(0);
        var enemy = battle.Enemies[0];
        enemy.Health = 50;
        enemy.Position = new Vector3(0, 0.45f, -9);
        Run(battle, 3.5, () => Idle);
        battle.Step(Dt, AimAt(enemy.Position));
        Run(battle, 3.9, () => Idle);
        Assert.Equal(1, battle.Score.Combo);
        Assert.Equal(1, Run(battle, 0.2, () => Idle)[BattleEventKind.ComboLost]);
        Assert.Equal(0, battle.Score.Combo);
    }

    [Fact]
    public void ALostPipDropsTheComboByOneTier()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        Crowd(battle);
        for (var kill = 0; kill < 13; kill++)
        {
            battle.Score.AwardCombo(0);
        }

        Assert.Equal(3, battle.Score.Multiplier);
        battle.Enemies[0].Enter(EnemyState.Telegraph);
        Run(battle, 1.05, () => Idle);
        Assert.Equal((4, 5, 2), (battle.Vitals.Pips, battle.Score.Combo, battle.Score.Multiplier));
    }

    /// <summary>Otherwise the picture blends for ever between the last two steps, and every runner trembles.</summary>
    [Fact]
    public void WhenItIsOverNobodyIsBetweenTwoPlaces()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        Run(battle, 94.5, () => ShootTheNear(battle));
        battle.Spawn(EnemyKind.Clatterpail, 3, 20);
        var announcing = Put(battle, 0, 9);
        while (battle.Outcome == SessionOutcome.Running)
        {
            announcing.Enter(EnemyState.Telegraph);
            announcing.SecondsSinceHit = 0;
            battle.Step(Dt, Idle);
        }

        Assert.Equal(SessionOutcome.TimeUp, battle.Outcome);
        Assert.True(battle.EnemiesAlive > 0);
        foreach (var enemy in battle.Enemies)
        {
            Assert.Equal(enemy.Position, enemy.PreviousPosition);
            Assert.NotEqual(EnemyState.Telegraph, enemy.State);
            Assert.True(enemy.SecondsSinceHit > 1);
        }

        // Shoots everybody who comes near, so the fight lasts until the end.
        static BattleInput ShootTheNear(Battle battle)
        {
            foreach (var enemy in battle.Enemies)
            {
                if (enemy is { IsActive: true, Distance: < 15 })
                {
                    return AimAt(enemy.Position);
                }
            }

            return Idle;
        }
    }

    [Fact]
    public void AHitOnTheLastPipBeforeSixtySecondsCostsTheWholeCombo()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        Run(battle, 40, () => Idle);
        Assert.Equal(1, battle.Vitals.Pips);
        for (var kill = 0; kill < 30; kill++)
        {
            battle.Score.AwardCombo(0);
        }

        var saved = false;
        for (var step = 0; step < 300 && !saved; step++)
        {
            battle.Score.KeepAlive();
            battle.Step(Dt, Idle);
            foreach (var item in battle.Events)
            {
                saved |= item is { Kind: BattleEventKind.PlayerHurt, Value: 0 };
            }
        }

        Assert.True(saved);
        Assert.Equal(0, battle.Score.Combo);
        Assert.Equal(1, battle.Vitals.Pips);
    }

    [Fact]
    public void TimeUpPaysForEveryPipOnce()
    {
        var battle = new Battle(SisterId.Oda, 3);
        Crowd(battle);
        Run(battle, 94.9, () => Idle);
        Assert.Equal(SessionOutcome.Running, battle.Outcome);
        var counts = Run(battle, 0.2, () => Idle);
        Assert.Equal(SessionOutcome.TimeUp, battle.Outcome);
        Assert.InRange(battle.Elapsed, 95 - 1e-6, 95 + Dt);
        Run(battle, 5, () => Idle);
        Assert.Equal(SessionOutcome.TimeUp, battle.Outcome);
        Assert.Equal(1, counts[BattleEventKind.SessionEnded]);
        Assert.Equal(Tuning.MaximumPips * 500, battle.Score.Score);
        Assert.Equal(0, battle.TimeLeft);
    }

    [Theory]
    [InlineData(SisterId.Tansy, 9f, 100)]
    [InlineData(SisterId.Oda, 11f, 150)]
    [InlineData(SisterId.Oda, 11.1f, 100)]
    public void AKillScoresAndOnlyOdaGetsTheCloseBonus(SisterId sister, float distance, int expected)
    {
        var battle = new Battle(sister, 1);
        var enemy = Put(battle, 0.6f, distance);
        var counts = Run(battle, 0.2, () => AimAt(enemy.Position));
        Assert.False(enemy.IsActive);
        Assert.Equal(expected, battle.Score.Score);
        Assert.Equal(1, battle.Score.Kills);
        Assert.Equal(1, counts[BattleEventKind.EnemyKilled]);
        Assert.Equal(0, battle.EnemiesAlive);
    }

    [Fact]
    public void AFullStreetRefusesMoreInsteadOfCrashing()
    {
        var battle = new Battle(SisterId.Oda, 1);
        for (var index = 0; index < Tuning.MaximumEnemies; index++)
        {
            Assert.NotNull(battle.Spawn(EnemyKind.Clatterpail, 3, 20));
        }

        Assert.Null(battle.Spawn(EnemyKind.Clatterpail, 3, 20));
    }

    [Theory]
    [InlineData(SisterId.Tansy)]
    [InlineData(SisterId.Oda)]
    public void TenMinutesOfPlayAllocateNothing(SisterId sister)
    {
        // Aims at whoever is nearest, or only sweeps about: the first lasts until time is up, the second does not.
        static void Play(Battle battle, bool isGood)
        {
            for (var step = 0; battle.Outcome == SessionOutcome.Running; step++)
            {
                var target = new Vector3(MathF.Sin(step * 0.05f) * 3, 0.45f, -9);
                var nearest = float.PositiveInfinity;
                foreach (var enemy in battle.Enemies)
                {
                    if (isGood && enemy.IsActive && enemy.Distance < nearest)
                    {
                        nearest = enemy.Distance;
                        target = enemy.Position;
                    }
                }

                battle.Step(Dt, AimAt(target, step % 90 < 60));
            }
        }

        Play(new Battle(sister, 0), true);
        Play(new Battle(sister, 0), false);
        var played = 0.0;
        var endings = new HashSet<SessionOutcome>();
        for (var session = 0; played < 600; session++)
        {
            var battle = new Battle(sister, session);
            var before = GC.GetAllocatedBytesForCurrentThread();
            Play(battle, session % 2 == 0);
            Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
            played += battle.Elapsed;
            endings.Add(battle.Outcome);
        }

        Assert.Equal(2, endings.Count);
    }

    [Fact]
    public void SameSeedAndInputGiveTheSameFight()
    {
        static (int, int, double) Play()
        {
            var battle = new Battle(SisterId.Tansy, 42);
            for (var step = 0; step < 3000; step++)
            {
                battle.Step(Dt, AimAt(new Vector3(MathF.Sin(step * 0.03f) * 4, 0.45f, -10)));
            }

            return (battle.Score.Score, battle.Vitals.Pips, battle.Elapsed);
        }

        Assert.Equal(Play(), Play());
        Assert.True(Play().Item1 > 0);
    }

    [Fact]
    public void BrokenAimIsHarmless()
    {
        Assert.Equal(-Vector3.UnitZ, AimRay.Toward(Eye, Eye).Direction);
        Assert.Equal(-Vector3.UnitZ, AimRay.Toward(Eye, new Vector3(float.NaN, 0, 0)).Direction);
    }
}
