using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>Specials and ultimates of both sisters (docs/GDD.md sections 5 and 6).</summary>
public sealed partial class Battle
{
    private const double FirstJarSeconds = 0.35;
    private const double SecondsBetweenJars = 0.07;
    private const int NoSlot = -1;

    private static readonly Blow PartyJar = new(Damage: 4f, ArmourStrip: 2f);
    private static readonly Blow BigToll = new(Damage: 3f, ArmourStrip: float.MaxValue);
    private static readonly Blow Rocket = new(Damage: 2f);

    /// <summary>Two parties can overlap when the first one fills the Clapper again.</summary>
    private readonly JarInFlight[] _jars = new JarInFlight[2 * Tuning.PartyJars];
    private readonly bool[] _hasJar = new bool[Tuning.MaximumEnemies + 1];
    private double _untilRocket;

    /// <summary>Seconds left of the running ultimate, 0 when none runs.</summary>
    public double UltimateLeft { get; private set; }

    /// <summary>Oda's ultimate: enemies crawl and every swing hits all of them.</summary>
    public bool IsMidnight => UltimateLeft > 0 && Sister.Id == SisterId.Oda;

    private void StepPowers(double deltaSeconds, bool isPressed)
    {
        StepUltimate(deltaSeconds);
        StepJars(deltaSeconds);
        if (isPressed)
        {
            StartPower();
        }
    }

    private void StartPower()
    {
        // While an ultimate runs, the victory sign does nothing, so nobody spends the next power by accident.
        var power = UltimateLeft > 0 ? PowerKind.None : Clapper.Spend();
        if (power == PowerKind.None)
        {
            Raise(BattleEventKind.PowerRefused, Vector3.Zero, 0);
            return;
        }

        Raise(BattleEventKind.PowerStarted, Vector3.Zero, (float)power);
        if (power == PowerKind.Ultimate)
        {
            UltimateLeft = Tuning.UltimateSeconds;
            _untilRocket = Tuning.RocketSeconds;
        }
        else if (Sister.Id == SisterId.Tansy)
        {
            ThrowJars();
        }
        else
        {
            RingBigToll();
        }
    }

    private void StepUltimate(double deltaSeconds)
    {
        if (UltimateLeft <= 0)
        {
            return;
        }

        UltimateLeft -= deltaSeconds;
        _untilRocket -= deltaSeconds;
        while (Sister.Id == SisterId.Tansy && _untilRocket <= Epsilon)
        {
            _untilRocket += Tuning.RocketSeconds;
            FireRocket();
        }

        if (UltimateLeft <= Epsilon)
        {
            UltimateLeft = 0;
            Raise(BattleEventKind.PowerEnded, Vector3.Zero, (float)PowerKind.Ultimate);
        }
    }

    /// <summary>A rocket hits an enemy or the boss, picked at random, or bursts over the empty street.</summary>
    private void FireRocket()
    {
        var targets = EnemiesAlive + (Foreman.IsFighting ? 1 : 0);
        if (targets == 0)
        {
            var lane = _random.Next(Lanes.Count) + 1;
            Raise(BattleEventKind.RocketBurst, new Vector3(Lanes.X(lane, Lanes.FarDistance), 6f, -Lanes.FarDistance), 0);
            return;
        }

        var pick = _random.Next(targets);
        var slot = ForemanSlot;
        foreach (var enemy in _enemies)
        {
            if (enemy.IsFighting && pick-- == 0)
            {
                slot = enemy.Slot;
                break;
            }
        }

        Raise(BattleEventKind.RocketBurst, PlaceOfSlot(slot), 0, EnemyIn(slot));
        HitSlot(slot, Rocket, RocketOnForeman);
    }

    /// <summary>One jar for each of the six nearest enemies, the boss included. With fewer enemies some get more than one.</summary>
    private void ThrowJars()
    {
        Array.Clear(_hasJar);
        for (var number = 0; number < Tuning.PartyJars; number++)
        {
            var slot = NearestWithoutJar();
            if (slot == NoSlot)
            {
                Array.Clear(_hasJar);
                slot = NearestWithoutJar();
            }

            var place = EmptyStreet(number);
            if (slot != NoSlot)
            {
                _hasJar[slot] = true;
                place = PlaceOfSlot(slot);
            }

            var free = Array.FindIndex(_jars, static jar => jar.UntilBurst <= 0);
            var seconds = FirstJarSeconds + number * SecondsBetweenJars;
            _jars[free] = new JarInFlight(seconds, slot, EnemyIn(slot)?.Generation ?? 0, place);
            Raise(BattleEventKind.JarThrown, place, (float)seconds, EnemyIn(slot));
        }
    }

    /// <summary>The slot of the nearest enemy that has no jar yet, or <see cref="NoSlot"/>.</summary>
    private int NearestWithoutJar()
    {
        var nearest = Foreman.IsFighting && !_hasJar[ForemanSlot] ? ForemanSlot : NoSlot;
        var distance = nearest == ForemanSlot ? Foreman.Distance : float.PositiveInfinity;
        foreach (var enemy in _enemies)
        {
            if (enemy.IsFighting && !_hasJar[enemy.Slot] && enemy.Distance < distance)
            {
                nearest = enemy.Slot;
                distance = enemy.Distance;
            }
        }

        return nearest;
    }

    private Enemy? EnemyIn(int slot) => slot is NoSlot or ForemanSlot ? null : _enemies[slot];

    private void StepJars(double deltaSeconds)
    {
        for (var index = 0; index < _jars.Length; index++)
        {
            var jar = _jars[index];
            if (jar.UntilBurst <= 0)
            {
                continue;
            }

            jar = jar with { UntilBurst = jar.UntilBurst - deltaSeconds };
            _jars[index] = jar;
            if (jar.UntilBurst > Epsilon)
            {
                continue;
            }

            _jars[index] = default;
            BurstOnTarget(jar);
        }
    }

    /// <summary>A jar whose enemy fell in the meantime goes to the nearest one left.</summary>
    private void BurstOnTarget(JarInFlight jar)
    {
        var slot = jar.TargetSlot;
        if (slot == NoSlot || !IsInFight(slot, jar.TargetGeneration))
        {
            Array.Clear(_hasJar);
            slot = NearestWithoutJar();
        }

        Raise(BattleEventKind.JarBurst, slot == NoSlot ? jar.Place : PlaceOfSlot(slot), 0, EnemyIn(slot));
        if (slot != NoSlot)
        {
            HitSlot(slot, PartyJar, PartyJar);
        }
    }

    /// <summary>Cracks all armour, hurts and throws back everybody, and clears the air.</summary>
    private void RingBigToll()
    {
        foreach (var enemy in _enemies)
        {
            if (!enemy.IsFighting)
            {
                continue;
            }

            Hit(enemy, BigToll, enemy.Position);
            if (enemy.IsFighting)
            {
                ThrowBack(enemy, Tuning.BigTollPushMetres);
            }
        }

        Foreman.StripDoor();
        HitForeman(ForemanPart.Face, BigTollOnForeman, Foreman.PlaceOf(ForemanPart.Face));
        ClearSlag();
    }

    private static Vector3 EmptyStreet(int number) => new(Lanes.X(number % Lanes.Count + 1, 12f), 0.4f, -12f);

    private readonly record struct JarInFlight(double UntilBurst, int TargetSlot, int TargetGeneration, Vector3 Place);
}
