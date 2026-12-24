using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>
/// The boss: a furnace with a clock face and two crane arms (docs/GDD.md section 7). He knows his three shifts, his
/// attacks and his body. What they do to the sister is decided by the <see cref="Battle"/>.
/// </summary>
public sealed class Foreman
{
    public const float MaximumHealth = 280f;
    public const float MaximumDoorArmour = 12f;

    /// <summary>Share of his health at which the second and the third shift start.</summary>
    public const float SecondShift = 0.66f;
    public const float ThirdShift = 0.33f;

    public const double ArrivalSeconds = 1.0;
    public const float StandingDistance = 17f;
    public const float LeaningDistance = 10f;

    public const double SlamSeconds = 1.6;
    public const int SlamPips = 2;
    public const double VolleySeconds = 1.0;
    public const int VolleyLobs = 3;
    public const double LobSpacing = 0.6;
    public const double RestSeconds = 1.75;
    public const double OvertimeRestSeconds = 1.4;

    /// <summary>A rest is up to this much shorter or longer, so nobody meets him in a fixed rhythm.</summary>
    public const double RestSpread = 0.25;
    public const double StunSeconds = 2.0;

    private const double Epsilon = 1e-9;
    private const double LeanInSeconds = 0.4;
    private const double LeanBackSeconds = 0.6;
    private const float OpenDoorFactor = 1.5f;
    private const float BodyFactor = 0.5f;
    private const float KnuckleSide = 3.0f;

    private static readonly float[] Radii = [0.6f, 0.9f, 0.8f, 1.4f];

    private readonly Random _random;
    private readonly float _knuckleHealth;
    private double _lean;
    private ForemanAttack _lastArm = ForemanAttack.RightSlam;
    private double _restSpread;

    /// <param name="random">Varies his rests.</param>
    /// <param name="knuckleHealth">Damage to the glowing knuckle that cancels a slam.</param>
    internal Foreman(Random random, float knuckleHealth)
    {
        _random = random;
        _knuckleHealth = knuckleHealth;
    }

    public ForemanState State { get; private set; } = ForemanState.Away;

    /// <summary>Seconds in the current state.</summary>
    public double StateSeconds { get; private set; }

    /// <summary>The attack that runs now, or the last one.</summary>
    public ForemanAttack Attack { get; private set; } = ForemanAttack.Volley;

    /// <summary>He rests because his fist has just come down. After a broken knuckle it never did.</summary>
    public bool HasSlammed { get; private set; }
    public float Health { get; private set; } = MaximumHealth;
    public float DoorArmour { get; private set; } = MaximumDoorArmour;

    /// <summary>What the knuckle still takes before the slam is cancelled.</summary>
    public float KnuckleLeft { get; private set; }

    /// <summary>1 to 3. He never goes back to an earlier one.</summary>
    public int Shift => Health > MaximumHealth * SecondShift ? 1 : Health > MaximumHealth * ThirdShift ? 2 : 3;
    public bool IsDoorOpen => Shift > 1;

    /// <summary>Can be hit and attacks.</summary>
    public bool IsFighting => State is not (ForemanState.Away or ForemanState.Arriving or ForemanState.Down);
    public bool IsAnnouncingSlam => State == ForemanState.Announcing && Attack != ForemanAttack.Volley;

    /// <summary>0 to 1 while he announces an attack, otherwise 0.</summary>
    public double AnnounceProgress => State == ForemanState.Announcing ? Math.Min(1, StateSeconds / AnnounceSeconds(Attack)) : 0;

    /// <summary>0 while he stands, 1 while he leans in.</summary>
    public float Lean => (float)_lean;
    public float Distance => float.Lerp(StandingDistance, LeaningDistance, Lean);
    public double SecondsSinceHit { get; private set; } = double.PositiveInfinity;

    /// <summary>What he will do after this rest: arm by arm, then volleys, then both in turn.</summary>
    public ForemanAttack NextAttack => Shift == 2 || (Shift == 3 && Attack != ForemanAttack.Volley)
        ? ForemanAttack.Volley
        : _lastArm == ForemanAttack.LeftSlam ? ForemanAttack.RightSlam : ForemanAttack.LeftSlam;

    /// <summary>Lumps of slag thrown in the running volley, or in the last one.</summary>
    internal int Thrown { get; private set; }

    /// <summary>Hits of the running attack that are still to come. Slag that is already in the air does not count.</summary>
    internal int HitsToCome => State switch
    {
        ForemanState.Announcing => HitsOf(Attack),
        ForemanState.Throwing => VolleyLobs - Thrown,
        _ => 0
    };

    public static float RadiusOf(ForemanPart part) => Radii[(int)part];

    /// <summary>Centre of a part. The knuckle is the one of the arm that slams.</summary>
    public Vector3 PlaceOf(ForemanPart part)
    {
        const int middleLane = (Lanes.Count + 1) / 2;
        var middle = Lanes.X(middleLane, Distance);
        return part switch
        {
            ForemanPart.Knuckle => new Vector3(middle + (Attack == ForemanAttack.LeftSlam ? -KnuckleSide : KnuckleSide), 2.6f, -Distance),
            ForemanPart.Door => new Vector3(middle, float.Lerp(2.0f, 1.35f, Lean), -Distance),
            ForemanPart.Face => new Vector3(middle, float.Lerp(5.0f, 4.2f, Lean), -Distance),
            _ => new Vector3(middle, 3.0f, -Distance)
        };
    }

    public bool CanBeHit(ForemanPart part) => IsFighting && part switch
    {
        ForemanPart.Knuckle => IsAnnouncingSlam,
        ForemanPart.Door => IsDoorOpen,
        _ => true
    };

    /// <summary>The first part within reach of an aim, or null.</summary>
    public ForemanPart? PartUnder(AimRay aim, float reach)
    {
        for (var part = ForemanPart.Knuckle; part <= ForemanPart.Body; part++)
        {
            var place = PlaceOf(part);
            if (CanBeHit(part) && aim.Along(place) > 0 && aim.Miss(place) <= RadiusOf(part) + reach)
            {
                return part;
            }
        }

        return null;
    }

    /// <summary>The first part within reach of an explosion, or null.</summary>
    public ForemanPart? PartNear(Vector3 centre, float reach)
    {
        for (var part = ForemanPart.Knuckle; part <= ForemanPart.Body; part++)
        {
            if (CanBeHit(part) && Vector3.Distance(centre, PlaceOf(part)) <= RadiusOf(part) + reach)
            {
                return part;
            }
        }

        return null;
    }

    internal static int HitsOf(ForemanAttack attack) => attack == ForemanAttack.Volley ? VolleyLobs : 1;

    /// <summary>From the first sign of an attack until one of its hits reaches the sister.</summary>
    internal static double SecondsToHit(ForemanAttack attack, int number) =>
        attack == ForemanAttack.Volley ? VolleySeconds + number * LobSpacing + Tuning.SlagFlightSeconds : SlamSeconds;

    /// <summary>From now until the next hit of the running attack (0), or a later one.</summary>
    internal double SecondsToHit(int number) => State == ForemanState.Throwing
        ? SecondsToHit(Attack, Thrown + number) - VolleySeconds - StateSeconds
        : SecondsToHit(Attack, number) - StateSeconds;

    internal void Arrive() => Enter(ForemanState.Arriving);

    /// <param name="deltaSeconds">Enemy time, which runs slower during Midnight.</param>
    /// <param name="realSeconds">Time for the player, who sees how long a hit flashes.</param>
    /// <param name="mayAnnounce">False while his next attack would land too close to another one.</param>
    internal ForemanSignal Step(double deltaSeconds, double realSeconds, bool mayAnnounce)
    {
        StateSeconds += deltaSeconds;
        SecondsSinceHit += realSeconds;
        var isLeaningIn = IsAnnouncingSlam || State == ForemanState.Stunned;
        _lean = Math.Clamp(_lean + (isLeaningIn ? deltaSeconds / LeanInSeconds : -deltaSeconds / LeanBackSeconds), 0, 1);
        switch (State)
        {
            case ForemanState.Arriving when IsOver(ArrivalSeconds):
            case ForemanState.Stunned when IsOver(StunSeconds):
            case ForemanState.Throwing when IsOver((VolleyLobs - 1) * LobSpacing + Tuning.SlagFlightSeconds):
                Rest();
                break;
            case ForemanState.Resting when mayAnnounce && IsOver((Shift == 3 ? OvertimeRestSeconds : RestSeconds) + _restSpread):
                Announce();
                return ForemanSignal.Announced;
            case ForemanState.Announcing when IsOver(AnnounceSeconds(Attack)):
                if (Attack != ForemanAttack.Volley)
                {
                    Rest();
                    HasSlammed = true;
                    return ForemanSignal.Slammed;
                }

                Enter(ForemanState.Throwing);
                Thrown = 1;
                return ForemanSignal.Threw;
            case ForemanState.Throwing when Thrown < VolleyLobs && IsOver(Thrown * LobSpacing):
                Thrown++;
                return ForemanSignal.Threw;
        }

        return ForemanSignal.None;
    }

    /// <summary>The session is over: he announces nothing that never comes, and no hit goes on flashing.</summary>
    internal void Settle()
    {
        SecondsSinceHit = double.PositiveInfinity;
        if (State == ForemanState.Announcing)
        {
            Enter(ForemanState.Resting);
        }
    }

    /// <summary>Takes a hit and returns the damage done.</summary>
    internal float Hit(ForemanPart part, in Blow blow)
    {
        var damage = blow.Damage;
        switch (part)
        {
            case ForemanPart.Knuckle:
                KnuckleLeft -= damage;
                break;
            case ForemanPart.Door when DoorArmour > 0:
                damage *= blow.ArmouredShare;
                DoorArmour = Math.Max(0, DoorArmour - blow.ArmourStrip);
                break;
            case ForemanPart.Door:
                damage *= OpenDoorFactor;
                break;
            case ForemanPart.Body:
                damage *= BodyFactor;
                break;
        }

        Health = Math.Max(0, Health - damage);
        SecondsSinceHit = 0;
        if (Health <= 0)
        {
            Enter(ForemanState.Down);
        }
        else if (IsAnnouncingSlam && KnuckleLeft <= 0)
        {
            Enter(ForemanState.Stunned);
        }

        return damage;
    }

    /// <summary>The Big Toll strips the door, if it is open already.</summary>
    internal void StripDoor() => DoorArmour = IsDoorOpen ? 0 : DoorArmour;

    private void Announce()
    {
        Attack = NextAttack;
        _lastArm = Attack == ForemanAttack.Volley ? _lastArm : Attack;
        KnuckleLeft = _knuckleHealth;
        Enter(ForemanState.Announcing);
    }

    private void Rest()
    {
        _restSpread = RestSpread * (2 * _random.NextDouble() - 1);
        Enter(ForemanState.Resting);
    }

    private static double AnnounceSeconds(ForemanAttack attack) => attack == ForemanAttack.Volley ? VolleySeconds : SlamSeconds;

    private bool IsOver(double seconds) => StateSeconds >= seconds - Epsilon;

    private void Enter(ForemanState state)
    {
        State = state;
        StateSeconds = 0;
        HasSlammed = false;
    }
}
