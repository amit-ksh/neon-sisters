using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>The fight against the boss: what his attacks do, who helps him, and what a hit on him is worth.</summary>
public sealed partial class Battle
{
    /// <summary>Stands for the boss where the other enemies have the number of their slot.</summary>
    private const int ForemanSlot = Tuning.MaximumEnemies;
    private const double SecondsBetweenPails = 5.0;
    private const float PailDistance = 24f;
    private const double SecondsBetweenCarboys = 3.0;
    private const float CarboyDistance = 22f;
    private const float DamagePerCharge = 12f;
    private const int KnucklePoints = 300;
    private const int ForemanPoints = 2000;

    /// <summary>The three lumps of a volley take different ways, so one aim cannot catch them all.</summary>
    private static readonly Vector3[] VolleyArches = [new(-3.2f, 1.0f, 0f), new(3.2f, 1.0f, 0f), new(0f, 2.6f, 0f)];
    private static readonly Blow BigTollOnForeman = new(Damage: 25f);
    private static readonly Blow RocketOnForeman = new(Damage: 1.5f);

    private double _untilHelpers;
    private bool _isRightCarboyNext;

    public Foreman Foreman { get; }

    private void StepForeman(double enemySeconds, double realSeconds)
    {
        switch (Foreman.Step(enemySeconds, realSeconds, MayForemanAnnounce()))
        {
            case ForemanSignal.Announced:
                var part = Foreman.IsAnnouncingSlam ? ForemanPart.Knuckle : ForemanPart.Door;
                Raise(BattleEventKind.ForemanAnnounced, Foreman.PlaceOf(part), (float)Foreman.Attack);
                break;
            case ForemanSignal.Slammed:
                var place = Foreman.PlaceOf(ForemanPart.Knuckle);
                Raise(BattleEventKind.ForemanSlammed, place, Foreman.SlamPips);
                Receive(Foreman.SlamPips, place);
                break;
            case ForemanSignal.Threw:
                Lob(ForemanSlot, 0, Foreman.PlaceOf(ForemanPart.Door), VolleyArches[Foreman.Thrown - 1]);
                break;
        }

        if (Foreman.IsFighting)
        {
            SendHelpers(enemySeconds);
        }
    }

    /// <summary>None of his next hits may come too close to what the others have already started.</summary>
    private bool MayForemanAnnounce()
    {
        var attack = Foreman.NextAttack;
        for (var number = 0; number < Foreman.HitsOf(attack); number++)
        {
            if (LandsTooClose(Foreman.SecondsToHit(attack, number)))
            {
                return false;
            }
        }

        return true;
    }

    /// <summary>Two pails at a time in his second shift, one carboy at a time in the third.</summary>
    private void SendHelpers(double enemySeconds)
    {
        _untilHelpers -= enemySeconds;
        if (Foreman.Shift == 1 || _untilHelpers > 0)
        {
            return;
        }

        if (Foreman.Shift == 2)
        {
            _untilHelpers = SecondsBetweenPails;
            SendHelper(EnemyKind.Clatterpail, 1, PailDistance);
            SendHelper(EnemyKind.Clatterpail, Lanes.Count, PailDistance);
        }
        else
        {
            _untilHelpers = SecondsBetweenCarboys;
            SendHelper(EnemyKind.Carboy, _isRightCarboyNext ? 4 : 2, CarboyDistance);
            _isRightCarboyNext = !_isRightCarboyNext;
        }
    }

    private void SendHelper(EnemyKind kind, int lane, float distance)
    {
        if (EnemiesAlive < _script.CrowdAt(Elapsed).Most)
        {
            Spawn(kind, lane, distance);
        }
    }

    private void HitForeman(ForemanPart part, in Blow blow, Vector3 point)
    {
        if (!Foreman.IsFighting)
        {
            return;
        }

        var shift = Foreman.Shift;
        var wasStunned = Foreman.State == ForemanState.Stunned;
        var isArmoured = part == ForemanPart.Door && Foreman.DoorArmour > 0;
        var damage = Foreman.Hit(part, blow);
        Score.KeepAlive();
        Raise(BattleEventKind.ForemanHit, point, damage);
        ChargeClapper(damage / DamagePerCharge);
        if (isArmoured)
        {
            Raise(Foreman.DoorArmour > 0 ? BattleEventKind.ArmourHit : BattleEventKind.ArmourBroken, point, Foreman.DoorArmour);
        }

        if (Foreman.State == ForemanState.Down)
        {
            Score.CountKill();
            Raise(BattleEventKind.ForemanDefeated, Foreman.PlaceOf(ForemanPart.Face), 0);
            Raise(BattleEventKind.ScoreAwarded, Foreman.PlaceOf(ForemanPart.Face), Score.AwardCombo(ForemanPoints));
            return;
        }

        if (!wasStunned && Foreman.State == ForemanState.Stunned)
        {
            Raise(BattleEventKind.KnuckleBroken, point, (float)Foreman.StunSeconds);
            Raise(BattleEventKind.ScoreAwarded, point, Score.AwardCombo(KnucklePoints));
        }

        if (Foreman.Shift != shift)
        {
            StartForemanShift();
        }
    }

    private void StartForemanShift()
    {
        Raise(BattleEventKind.ForemanShiftStarted, Foreman.PlaceOf(ForemanPart.Door), Foreman.Shift);
        _untilHelpers = 0;
        if (Foreman.Shift == 3)
        {
            StartFinale();
        }
    }

    /// <summary>Where an enemy is, or the open door of the boss.</summary>
    private Vector3 PlaceOfSlot(int slot) => slot == ForemanSlot ? Foreman.PlaceOf(ForemanPart.Door) : _enemies[slot].Position;

    /// <summary>True when the same enemy that had this slot at the time still fights.</summary>
    private bool IsInFight(int slot, int generation) =>
        slot == ForemanSlot ? Foreman.IsFighting : _enemies[slot].IsFighting && _enemies[slot].Generation == generation;

    /// <summary>Hits an enemy or the boss, wherever that is on him: it counts as the face.</summary>
    private void HitSlot(int slot, in Blow blow, in Blow onForeman)
    {
        if (slot == ForemanSlot)
        {
            HitForeman(ForemanPart.Face, onForeman, Foreman.PlaceOf(ForemanPart.Face));
        }
        else
        {
            Hit(_enemies[slot], blow, _enemies[slot].Position);
        }
    }
}
