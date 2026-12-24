using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NeonSisters.Gameplay;
using Xunit;
using static NeonSisters.Tests.Arena;

namespace NeonSisters.Tests;

/// <summary>The boss, from his arrival to the last bell.</summary>
public class ForemanTests
{
    /// <summary>He comes at once, and nobody else does unless he calls for help.</summary>
    private static readonly WaveScript BossFight = WaveScript.EmptyStreet with
    {
        Parts = [new LevelPart(3, false, 0, Tuning.PlaySeconds, HasForeman: true)],
        Crowds = [new CrowdSize(0, 0, 3)]
    };

    private readonly record struct Entry(double Second, BattleEventKind Kind, float Value, Vector3 Place);

    private static Battle Fight(SisterId sister, int seed = 1) => new(sister, seed, BossFight);

    /// <summary>A fight in which he has already lost some health and has just begun to rest.</summary>
    private static Battle FightFrom(float health, SisterId sister = SisterId.Tansy)
    {
        var battle = Fight(sister);
        Run(battle, 1.0, () => Idle);
        battle.Foreman.Hit(ForemanPart.Face, new Blow(Foreman.MaximumHealth - health));
        return battle;
    }

    private static List<Entry> Record(Battle battle, double seconds, Func<BattleInput> input)
    {
        var entries = new List<Entry>();
        var end = battle.Elapsed + seconds - Dt / 2;
        while (battle.Elapsed < end && battle.Outcome == SessionOutcome.Running)
        {
            battle.Step(Dt, input());
            foreach (var item in battle.Events)
            {
                entries.Add(new Entry(battle.Elapsed, item.Kind, item.Value, item.Position));
            }
        }

        return entries;
    }

    private static double[] Times(IEnumerable<Entry> entries, BattleEventKind kind) =>
        entries.Where(entry => entry.Kind == kind).Select(entry => Math.Round(entry.Second, 3)).ToArray();

    /// <summary>A player who never gets hurt, so the fight is only about him.</summary>
    private static BattleInput Safe(Battle battle, BattleInput input)
    {
        battle.Vitals.Heal(Tuning.MaximumPips);
        return input;
    }

    private static BattleInput AimAtPart(Battle battle, ForemanPart part) => AimAt(battle.Foreman.PlaceOf(part));

    [Fact]
    public void HeComesThroughTheGateForASecondAndCannotBeHurtUntilThen()
    {
        var battle = Fight(SisterId.Tansy);
        battle.Step(Dt, Idle);
        Assert.Equal(1, Count(battle, BattleEventKind.ForemanArrived));
        var counts = Run(battle, 0.9, () => AimAtPart(battle, ForemanPart.Face));
        Assert.Equal(8, counts[BattleEventKind.ShotFired]);
        Assert.Equal(0, counts[BattleEventKind.ForemanHit]);
        Assert.Equal(Foreman.MaximumHealth, battle.Foreman.Health);
        Assert.True(Run(battle, 0.3, () => AimAtPart(battle, ForemanPart.Face))[BattleEventKind.ForemanHit] >= 1);
    }

    [Fact]
    public void InTheLevelHeComesAtSecondSixty()
    {
        var battle = new Battle(SisterId.Tansy, 1);
        var entries = Record(battle, 62, () => Safe(battle, Idle));
        Assert.Equal([60.0], Times(entries, BattleEventKind.ForemanArrived).Select(second => Math.Round(second, 1)));
        Assert.True(battle.Foreman.IsFighting);
    }

    /// <summary>No two rests are alike, so nobody meets him in a fixed rhythm.</summary>
    private static void AssertRest(double seconds, double usual) =>
        Assert.InRange(seconds, usual - Foreman.RestSpread - 1e-3, usual + Foreman.RestSpread + Dt + 1e-3);

    private static void WaitUntil(Battle battle, Func<bool> isTrue)
    {
        for (var step = 0; step < 60 * 10 && !isTrue(); step++)
        {
            battle.Step(Dt, Idle);
        }

        Assert.True(isTrue());
    }

    [Fact]
    public void HeSlamsArmByArmAndRestsInBetween()
    {
        var battle = Fight(SisterId.Tansy);
        var entries = Record(battle, 11.75, () => Safe(battle, Idle));
        var announced = Times(entries, BattleEventKind.ForemanAnnounced);
        var slammed = Times(entries, BattleEventKind.ForemanSlammed);
        Assert.Equal(3, slammed.Length);
        for (var slam = 0; slam < 3; slam++)
        {
            // After a second for his arrival, 1.75 s of rest and 1.6 s of warning in turn.
            AssertRest(announced[slam] - (slam == 0 ? 1.0 : slammed[slam - 1]), 1.75);
            Assert.Equal(1.6, slammed[slam] - announced[slam], 2);
        }

        Assert.NotEqual(announced[1] - slammed[0], announced[2] - slammed[1], 2);
        Assert.Equal([ForemanAttack.LeftSlam, ForemanAttack.RightSlam, ForemanAttack.LeftSlam],
            entries.Where(entry => entry.Kind == BattleEventKind.ForemanAnnounced).Take(3).Select(entry => (ForemanAttack)entry.Value));
        var knuckles = entries.Where(entry => entry.Kind == BattleEventKind.ForemanSlammed).Select(entry => entry.Place.X).ToArray();
        Assert.True(knuckles[0] < -1);
        Assert.True(knuckles[1] > 2);
        Assert.Equal([2f, 2f, 2f], entries.Where(entry => entry.Kind == BattleEventKind.PlayerHurt).Select(entry => entry.Value));
    }

    [Fact]
    public void ForASlamHeLeansInToTenMetresAndBackAgain()
    {
        var battle = Fight(SisterId.Oda);
        WaitUntil(battle, () => battle.Foreman.IsAnnouncingSlam);
        Run(battle, 0.5, () => Idle);
        Assert.Equal(10f, battle.Foreman.Distance, 3);
        Run(battle, 1.15, () => Idle);
        Assert.Equal(ForemanState.Resting, battle.Foreman.State);
        Assert.InRange(battle.Foreman.Distance, 10f, 11f);
        Run(battle, 0.6, () => Idle);
        Assert.Equal(17f, battle.Foreman.Distance, 3);
    }

    [Fact]
    public void ForAThrowHeStaysWhereHeIs()
    {
        var battle = FightFrom(120);
        WaitUntil(battle, () => battle.Foreman.State == ForemanState.Announcing);
        Run(battle, 0.5, () => Idle);
        Assert.Equal((ForemanState.Announcing, ForemanAttack.Volley), (battle.Foreman.State, battle.Foreman.Attack));
        Assert.Equal(17f, battle.Foreman.Distance, 3);
    }

    [Fact]
    public void EnoughDamageToTheKnuckleCancelsTheSlamAndStunsHim()
    {
        var battle = Fight(SisterId.Tansy);
        Run(battle, 2.4, () => Idle);
        // Before he announces, there is no knuckle to hit.
        Assert.False(battle.Foreman.CanBeHit(ForemanPart.Knuckle));
        var entries = Record(battle, 1.7, () => AimAtPart(battle, ForemanPart.Knuckle));
        Assert.Empty(Times(entries, BattleEventKind.ForemanSlammed));
        var broken = Assert.Single(Times(entries, BattleEventKind.KnuckleBroken));
        Assert.Equal(300f, Assert.Single(entries, entry => entry.Kind == BattleEventKind.ScoreAwarded).Value);
        Assert.Equal(ForemanState.Stunned, battle.Foreman.State);
        Assert.Equal(10f, battle.Foreman.Distance, 3);
        entries = Record(battle, 4.1, () => Idle);
        // 2 s without a move, still leaning in, then the usual rest.
        AssertRest(Times(entries, BattleEventKind.ForemanAnnounced).First() - broken - 2, 1.75);
        Assert.Equal(ForemanAttack.RightSlam, battle.Foreman.Attack);
    }

    [Theory]
    [InlineData(SisterId.Tansy, 6.9f, false)]
    [InlineData(SisterId.Tansy, 7f, true)]
    [InlineData(SisterId.Oda, 10.9f, false)]
    [InlineData(SisterId.Oda, 11f, true)] // One swing from close by does 10.
    public void TheKnuckleBreaksAndIsWholeAgainForTheNextSlam(SisterId sister, float damage, bool breaks)
    {
        var battle = Fight(sister);
        for (var slam = 0; slam < 2; slam++)
        {
            while (!battle.Foreman.IsAnnouncingSlam)
            {
                battle.Step(Dt, Idle);
            }

            battle.Foreman.Hit(ForemanPart.Knuckle, new Blow(damage));
            Assert.Equal(breaks, battle.Foreman.State == ForemanState.Stunned);
            Run(battle, 2.1, () => Idle);
        }

        Assert.Equal(Foreman.MaximumHealth - 2 * damage, battle.Foreman.Health, 3);
    }

    [Theory]
    [InlineData(ForemanPart.Knuckle, 200f, 4f)]
    [InlineData(ForemanPart.Face, 200f, 4f)]
    [InlineData(ForemanPart.Body, 200f, 2f)]
    [InlineData(ForemanPart.Door, 100f, 6f)]
    public void EveryPartTakesItsShareOfAHit(ForemanPart part, float health, float expected)
    {
        var foreman = FightFrom(health).Foreman;
        foreman.StripDoor();
        Assert.Equal(expected, foreman.Hit(part, new Blow(4f)));
        Assert.Equal(health - expected, foreman.Health);
    }

    [Theory]
    [InlineData(185f, 1, false)]
    [InlineData(184f, 2, true)]
    [InlineData(93f, 2, true)]
    [InlineData(92f, 3, true)]
    public void HisShiftsStartAtTwoThirdsAndAtOneThird(float health, int shift, bool isDoorOpen)
    {
        var foreman = FightFrom(health).Foreman;
        Assert.Equal(shift, foreman.Shift);
        Assert.Equal(isDoorOpen, foreman.IsDoorOpen);
        Assert.Equal(isDoorOpen, foreman.CanBeHit(ForemanPart.Door));
    }

    /// <summary>12 armour: Oda's hammer takes 3 off with each swing and does half the damage until then.</summary>
    [Fact]
    public void TheDoorHasArmourFirstAndThenTakesHalfMore()
    {
        var foreman = FightFrom(132, SisterId.Oda).Foreman;
        var swing = new Blow(5f, SisterStats.Oda.ArmouredShare, SisterStats.Oda.ArmourStrip);
        for (var hit = 1; hit <= 4; hit++)
        {
            Assert.Equal(2.5f, foreman.Hit(ForemanPart.Door, swing));
            Assert.Equal(12f - 3 * hit, foreman.DoorArmour);
        }

        Assert.Equal(7.5f, foreman.Hit(ForemanPart.Door, swing));
        Assert.Equal(132f - 4 * 2.5f - 7.5f, foreman.Health);
    }

    [Fact]
    public void AVolleyIsThreeLumpsOfSlagAndTheRestStartsWhenTheLastOneIsDown()
    {
        var battle = FightFrom(120);
        var entries = Record(battle, 9, () => Safe(battle, Idle));
        var announced = Times(entries, BattleEventKind.ForemanAnnounced);
        // His helpers throw nothing, so all slag is his.
        Assert.Equal([1.0, 1.6, 2.2], Times(entries, BattleEventKind.SlagLobbed).Take(3).Select(second => Math.Round(second - announced[0], 2)));
        Assert.Equal([2.4, 3.0, 3.6], Times(entries, BattleEventKind.SlagLanded).Take(3).Select(second => Math.Round(second - announced[0], 2)));
        AssertRest(announced[1] - announced[0] - 3.6, 1.75);
        Assert.All(entries.Where(entry => entry.Kind == BattleEventKind.ForemanAnnounced), entry => Assert.Equal(ForemanAttack.Volley, (ForemanAttack)entry.Value));
    }

    [Fact]
    public void InOvertimeSlamsAndVolleysTakeTurnsAndHeRestsLess()
    {
        var battle = FightFrom(60);
        // Without helpers nobody can make him wait.
        var foreman = battle.Foreman;
        var attacks = new List<(double Second, ForemanAttack Attack)>();
        for (var step = 0; step < 60 * 16; step++)
        {
            if (foreman.Step(Dt, Dt, true) == ForemanSignal.Announced)
            {
                attacks.Add((step * Dt, foreman.Attack));
            }
        }

        // His second shift ended with a volley.
        Assert.Equal([ForemanAttack.LeftSlam, ForemanAttack.Volley, ForemanAttack.RightSlam, ForemanAttack.Volley], attacks.Take(4).Select(attack => attack.Attack));
        AssertRest(attacks[1].Second - attacks[0].Second - 1.6, 1.4);
        AssertRest(attacks[2].Second - attacks[1].Second - 3.6, 1.4);
    }

    [Fact]
    public void PailsHelpHimInTheSecondShiftAndCarboysInTheThird()
    {
        // Two pails at once, and after 5 s only one, because this street has room for three.
        var helpers = Helpers(185, 5.5);
        Assert.Equal([(EnemyKind.Clatterpail, 1, 24f), (EnemyKind.Clatterpail, 5, 24f), (EnemyKind.Clatterpail, 1, 24f)], helpers.Select(helper => helper.Who));
        Assert.Equal([0, 0, 5], helpers.Select(helper => Math.Round(helper.Second - helpers[0].Second, 1)));

        // A carboy every 3 s.
        helpers = Helpers(93, 7);
        Assert.Equal([(EnemyKind.Carboy, 2, 22f), (EnemyKind.Carboy, 4, 22f), (EnemyKind.Carboy, 2, 22f)], helpers.Select(helper => helper.Who));
        Assert.Equal([0, 3, 6], helpers.Select(helper => Math.Round(helper.Second - helpers[0].Second, 1)));

        static List<(double Second, (EnemyKind Kind, int Lane, float Distance) Who)> Helpers(float health, double seconds)
        {
            var battle = FightFrom(health);
            var shift = battle.Foreman.Shift;
            Assert.Equal(0, battle.EnemiesAlive);
            var found = new List<(double, (EnemyKind, int, float))>();
            for (var step = 0; step < seconds / Dt; step++)
            {
                // One rivet brings him to the next shift.
                battle.Step(Dt, Safe(battle, battle.Foreman.Shift == shift ? AimAtPart(battle, ForemanPart.Face) : Idle));
                foreach (var item in battle.Events)
                {
                    if (item.Kind == BattleEventKind.EnemySpawned)
                    {
                        found.Add((battle.Elapsed, (item.EnemyKind, battle.Enemies[item.EnemySlot].Lane, -item.Position.Z)));
                    }
                }
            }

            return found;
        }
    }

    [Theory]
    [InlineData(17f, true)]
    [InlineData(9f, false)]
    public void ACarboyThatBurstsBesideHimHurtsHimToo(float distance, bool isHurt)
    {
        var battle = FightFrom(250);
        var carboy = battle.Spawn(EnemyKind.Carboy, 2, distance)!;
        carboy.Health = 0.1f;
        battle.Step(Dt, AimAt(carboy.Position));
        Assert.False(carboy.IsActive);
        Assert.Equal(isHurt ? 244f : 250f, battle.Foreman.Health);
    }

    [Fact]
    public void WhenHeFallsTheFightIsWonAndEverySecondLeftIsPaid()
    {
        var battle = FightFrom(0.5f);
        var before = battle.Score.Score;
        var entries = Record(battle, 1, () => AimAtPart(battle, ForemanPart.Face));
        Assert.Equal(SessionOutcome.Victory, battle.Outcome);
        Assert.Single(Times(entries, BattleEventKind.ForemanDefeated));
        Assert.Equal(1, battle.Score.Kills);
        var secondsLeft = (int)Math.Ceiling(battle.TimeLeft);
        Assert.Equal(2000 + 5 * 500 + secondsLeft * 100, battle.Score.Score - before);
        // Nothing moves any more.
        var elapsed = battle.Elapsed;
        battle.Step(Dt, Idle);
        Assert.Equal(elapsed, battle.Elapsed);
    }

    [Fact]
    public void WhenTheTimeIsUpTheFightEndsWithoutAWinner()
    {
        var battle = Fight(SisterId.Tansy);
        Record(battle, 100, () => Safe(battle, Idle));
        Assert.Equal(SessionOutcome.TimeUp, battle.Outcome);
        Assert.InRange(battle.Elapsed, 95, 95.02);
        Assert.Equal(battle.Vitals.Pips * 500, battle.Score.Score);
        Assert.True(battle.Foreman.IsFighting);
    }

    /// <summary>What is left on the screen behind the results must not look as if something were about to happen.</summary>
    [Theory]
    [InlineData(SessionOutcome.TimeUp)]
    [InlineData(SessionOutcome.KnockedOut)]
    public void AtTheEndHeNeitherAnnouncesNorFlashes(SessionOutcome outcome)
    {
        var settled = 0;
        for (var seed = 1; seed <= 20; seed++)
        {
            var battle = Fight(SisterId.Tansy, seed);
            var wasBusy = false;
            while (battle.Outcome == SessionOutcome.Running)
            {
                wasBusy = battle.Foreman is { State: ForemanState.Announcing } or { SecondsSinceHit: < 0.1 };
                // A few rivets now and then: he must not fall before the end.
                var input = (battle.Elapsed + 0.1) % 1 < 0.2 ? AimAtPart(battle, ForemanPart.Body) : Idle;
                battle.Step(Dt, outcome == SessionOutcome.TimeUp ? Safe(battle, input) : input);
            }

            settled += wasBusy ? 1 : 0;
            Assert.Equal(outcome, battle.Outcome);
            Assert.NotEqual(ForemanState.Announcing, battle.Foreman.State);
            Assert.True(battle.Foreman.SecondsSinceHit > 1);
        }

        Assert.True(settled > 0);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void AHitOnHimFlashesJustAsLongAtMidnight(bool isMidnight)
    {
        var battle = FightFrom(275, SisterId.Oda);
        battle.Clapper.Add(isMidnight ? 100 : 0);
        battle.Step(Dt, isMidnight ? VictorySign : Idle);
        Assert.Equal(isMidnight, battle.IsMidnight);
        battle.Foreman.Hit(ForemanPart.Face, new Blow(1f));
        Assert.Equal(0, battle.Foreman.SecondsSinceHit);
        Run(battle, 0.1, () => Idle);
        Assert.Equal(0.1, battle.Foreman.SecondsSinceHit, 6);
    }

    [Fact]
    public void HisThirdShiftStartsTheFinaleAndCallsTheFirstCarboyAtOnce()
    {
        var battle = FightFrom(93);
        Assert.Equal(0f, battle.Clapper.Charge);
        var entries = Record(battle, 0.6, () => AimAtPart(battle, ForemanPart.Face));
        var shift = Assert.Single(Times(entries, BattleEventKind.ForemanShiftStarted));
        Assert.Equal([shift], Times(entries, BattleEventKind.FinaleStarted));
        Assert.Equal(3f, entries.Single(entry => entry.Kind == BattleEventKind.ForemanShiftStarted).Value);
        Assert.Equal(100f, battle.Clapper.Charge);
        Assert.InRange(Times(entries, BattleEventKind.EnemySpawned)[0] - shift, 0, 2 * Dt);
    }

    [Fact]
    public void ANewShiftDoesNotWaitForTheHelpersOfTheOldOne()
    {
        var battle = FightFrom(93);
        Run(battle, 0.5, () => Idle);
        // The pails have just come. One rivet later it is his third shift.
        Assert.Equal(2, battle.EnemiesAlive);
        var entries = Record(battle, 1, () => battle.Foreman.Shift == 2 ? AimAtPart(battle, ForemanPart.Face) : Idle);
        var shift = Assert.Single(Times(entries, BattleEventKind.ForemanShiftStarted));
        Assert.InRange(Assert.Single(Times(entries, BattleEventKind.EnemySpawned)) - shift, 0, 2 * Dt);
    }

    [Fact]
    public void TheComboCountsForHisFallToo()
    {
        var battle = FightFrom(0.5f);
        for (var kill = 0; kill < 11; kill++)
        {
            battle.Score.AwardCombo(0);
        }

        // He is the twelfth, and with twelve everything counts three times.
        Assert.Equal(2, battle.Score.Multiplier);
        var entries = Record(battle, 1, () => AimAtPart(battle, ForemanPart.Face));
        Assert.Equal(3 * 2000f, entries.Last(entry => entry.Kind == BattleEventKind.ScoreAwarded).Value);
    }

    [Fact]
    public void AMachineInFrontOfHimStopsTheRivets()
    {
        var battle = FightFrom(275);
        var face = battle.Foreman.PlaceOf(ForemanPart.Face);
        var shield = Put(battle, 0, 8, health: 99);
        shield.Position = Vector3.Lerp(Eye, face, 0.5f);
        Assert.Equal(0, Run(battle, 0.5, () => AimAt(face))[BattleEventKind.ForemanHit]);
        Assert.True(shield.Health < 99);
    }

    [Fact]
    public void HisFaceComesDownWhenHeLeansIn()
    {
        var battle = Fight(SisterId.Tansy);
        Run(battle, 1.1, () => Idle);
        Assert.Equal(5.0f, battle.Foreman.PlaceOf(ForemanPart.Face).Y, 3);
        WaitUntil(battle, () => battle.Foreman.Lean >= 1);
        Assert.Equal(4.2f, battle.Foreman.PlaceOf(ForemanPart.Face).Y, 3);
    }

    [Fact]
    public void JarsGoToTheNearestSoACloseMachineComesBeforeHim()
    {
        var battle = FightFrom(275);
        var pail = Put(battle, 0, 8, health: 99);
        battle.Clapper.Add(50);
        battle.Step(Dt, VictorySign);
        var first = battle.Events.ToArray().First(item => item.Kind == BattleEventKind.JarThrown);
        Assert.Equal(pail.Slot, first.EnemySlot);
    }

    [Fact]
    public void WhoFellsHimInTheMomentOfTheLastHitHasWon()
    {
        var battle = FightFrom(0.5f);
        battle.Vitals.Hurt(Tuning.MaximumPips, keepsLastPip: false);
        Assert.True(battle.Vitals.IsDown);
        battle.Step(Dt, AimAtPart(battle, ForemanPart.Face));
        Assert.Equal(SessionOutcome.Victory, battle.Outcome);
    }

    [Fact]
    public void HeWaitsWhenHisHitWouldLandWithSomebodyElses()
    {
        var battle = FightFrom(275);
        WaitUntil(battle, () => battle.Foreman.IsAnnouncingSlam);
        WaitUntil(battle, () => battle.Foreman.State == ForemanState.Resting);
        // Whoever announces 1.6 s before its hit, at every moment he could begin, keeps him waiting.
        var lamp = battle.Spawn(EnemyKind.Lamplugger, 1, 16)!;
        lamp.Stats = lamp.Stats with { TelegraphSeconds = 99 };
        for (var step = 0; step < 60 * 4; step++)
        {
            lamp.Enter(EnemyState.Telegraph);
            lamp.StateSeconds = lamp.Stats.SecondsToImpact - Foreman.SlamSeconds;
            battle.Step(Dt, Safe(battle, Idle));
            Assert.Equal(ForemanState.Resting, battle.Foreman.State);
        }

        lamp.Enter(EnemyState.Recover);
        Run(battle, 0.1, () => Safe(battle, Idle));
        Assert.True(battle.Foreman.IsAnnouncingSlam);
    }

    [Fact]
    public void NobodyAttacksIntoHisVolley()
    {
        var battle = FightFrom(120);
        WaitUntil(battle, () => battle.Foreman.State == ForemanState.Throwing);
        // Two lumps are still to come, 0.6 s apart: a pail (1.0 s) would land with the last of them only by chance.
        Assert.Equal(2, battle.Foreman.HitsToCome);
        Assert.Equal(0.6 + 1.4, battle.Foreman.SecondsToHit(0), 2);
        Assert.Equal(1.2 + 1.4, battle.Foreman.SecondsToHit(1), 2);
    }

    [Fact]
    public void WhoeverDoesNothingIsKnockedOutOnlyAfterSecondSixty()
    {
        var battle = Fight(SisterId.Tansy);
        Record(battle, 100, () => Idle);
        Assert.Equal(SessionOutcome.KnockedOut, battle.Outcome);
        Assert.InRange(battle.Elapsed, 60, 66);
    }

    [Fact]
    public void AllPowersCountAsHitsOnHisFace()
    {
        // The Big Toll takes the armour off an open door, but not off a closed one.
        var battle = FightFrom(250, SisterId.Oda);
        battle.Clapper.Add(50);
        battle.Step(Dt, VictorySign);
        Assert.Equal(225f, battle.Foreman.Health);
        Assert.Equal(12f, battle.Foreman.DoorArmour);
        battle = FightFrom(120, SisterId.Oda);
        battle.Clapper.Add(50);
        battle.Step(Dt, VictorySign);
        Assert.Equal(95f, battle.Foreman.Health);
        Assert.Equal(0f, battle.Foreman.DoorArmour);

        // Six jars of 4.
        battle = FightFrom(275);
        battle.Clapper.Add(50);
        battle.Step(Dt, VictorySign);
        Run(battle, 0.9, () => Idle);
        Assert.Equal(251f, battle.Foreman.Health);

        // 50 rockets of 1.5.
        battle = FightFrom(275);
        battle.Clapper.Add(100);
        battle.Step(Dt, VictorySign);
        Run(battle, 5.1, () => Safe(battle, Idle));
        Assert.Equal(200f, battle.Foreman.Health);
    }

    [Fact]
    public void DuringMidnightEverySwingHitsHimThreeTimesWhereverItGoes()
    {
        var battle = FightFrom(190, SisterId.Oda);
        battle.Clapper.Add(100);
        battle.Step(Dt, VictorySign);
        var counts = Run(battle, 0.5, () => FireIntoTheAir);
        Assert.Equal(1, counts[BattleEventKind.SwingLanded]);
        Assert.Equal(3, counts[BattleEventKind.ForemanHit]);
        Assert.Equal(175f, battle.Foreman.Health);
    }

    [Fact]
    public void OneSwingHitsHimOnceOnTheFirstPartUnderTheRing()
    {
        var battle = FightFrom(120, SisterId.Oda);
        // Between door and face both are under the ring, and the body as well.
        var between = Vector3.Lerp(battle.Foreman.PlaceOf(ForemanPart.Door), battle.Foreman.PlaceOf(ForemanPart.Face), 0.5f);
        Assert.Equal(ForemanPart.Door, battle.Foreman.PartUnder(AimRay.Toward(Eye, between), 1.3f));
        var counts = Run(battle, 0.5, () => AimAt(between));
        Assert.Equal(1, counts[BattleEventKind.ForemanHit]);
        Assert.Equal(117.5f, battle.Foreman.Health);
        Assert.Equal(1, counts[BattleEventKind.ArmourHit]);
    }

    [Fact]
    public void HitsOnHimKeepTheComboAndFillTheClapper()
    {
        var battle = FightFrom(275);
        while (!battle.Foreman.IsAnnouncingSlam)
        {
            battle.Step(Dt, Idle);
        }

        // Stunned, so he hits nobody for the next 5 s. The combo would end after 4 s.
        battle.Foreman.Hit(ForemanPart.Knuckle, new Blow(10f));
        battle.Score.AwardCombo(0);
        Run(battle, 5, () => AimAtPart(battle, ForemanPart.Body));
        Assert.Equal(1, battle.Score.Combo);
        Assert.True(battle.Foreman.Health < 255);
        Assert.Equal((265 - battle.Foreman.Health) / 12f, battle.Clapper.Charge, 2);
    }

    [Fact]
    public void SlagThatIsGuardedPerfectlyFliesBackIntoTheFurnace()
    {
        var battle = FightFrom(120);
        while (Count(battle, BattleEventKind.SlagLobbed) == 0)
        {
            battle.Step(Dt, Idle);
        }

        var health = battle.Foreman.Health;
        Run(battle, 1.2, () => Idle);
        var entries = Record(battle, 0.35, () => PalmUp);
        Assert.Single(Times(entries, BattleEventKind.SlagReturned));
        Run(battle, 1.2, () => PalmUp);
        Assert.True(battle.Foreman.Health < health);
    }

    /// <summary>Everybody together: no two hits within 0.6 s, at most two machines and he announce at the same time.</summary>
    [Theory]
    [InlineData(SisterId.Tansy, 200f)]
    [InlineData(SisterId.Tansy, 120f)]
    [InlineData(SisterId.Oda, 60f)]
    public void HisHitsAndThoseOfHisHelpersNeverCrowd(SisterId sister, float health)
    {
        var hits = 0;
        var ofHim = 0;
        for (var seed = 1; seed <= 5; seed++)
        {
            var battle = Fight(sister, seed);
            Run(battle, 1.0, () => Idle);
            battle.Foreman.Hit(ForemanPart.Face, new Blow(Foreman.MaximumHealth - health + 0.01f));
            var last = double.NegativeInfinity;
            while (battle.Outcome == SessionOutcome.Running)
            {
                battle.Step(Dt, Safe(battle, Idle));
                var telegraphs = battle.Enemies.ToArray().Count(enemy => enemy.State == EnemyState.Telegraph);
                Assert.InRange(telegraphs, 0, 2);
                foreach (var item in battle.Events)
                {
                    if (item.Kind is BattleEventKind.EnemyAttacked or BattleEventKind.SlagLanded or BattleEventKind.ForemanSlammed)
                    {
                        Assert.True(battle.Elapsed - last >= 0.6 - 1e-6, $"{battle.Elapsed - last} s at {battle.Elapsed}");
                        last = battle.Elapsed;
                        hits++;
                        ofHim += item.Kind == BattleEventKind.EnemyAttacked ? 0 : 1;
                    }
                }
            }
        }

        // The rule means nothing if nobody attacks.
        Assert.True(ofHim > 50, $"{ofHim} of {hits}");
    }
}
