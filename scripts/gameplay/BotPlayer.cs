using System;
using System.Numerics;

namespace NeonSisters.Gameplay;

/// <summary>
/// Plays the fight like a person: sees things late, aims past them, and raises the palm for some of the attacks
/// (docs/GDD.md section 11). It plays behind the attract screen and in the balance tests.
/// </summary>
/// <param name="profile">How well it plays.</param>
/// <param name="eye">Where the camera is.</param>
/// <param name="seed">The same seed plays the same way.</param>
public sealed class BotPlayer(BotProfile profile, Vector3 eye, int seed)
{
    private const int FirstSlag = Tuning.MaximumEnemies;
    private const int ForemanSlot = FirstSlag + Tuning.MaximumProjectiles;
    private const int Slots = ForemanSlot + 1;
    private const int Nothing = -1;

    /// <summary>The hand wanders from one aim error to the next in this time.</summary>
    private const double ErrorSeconds = 0.25;

    /// <summary>From an open palm or the victory sign back to a fist.</summary>
    private const double FistSeconds = 0.2;

    /// <summary>From the start of the victory sign until the game counts it.</summary>
    private const double SignSeconds = 0.35;

    /// <summary>The palm goes up at least this long before a hit lands.</summary>
    private const double ShortestLead = 0.15;

    /// <summary>A target is left only for one that is this much more urgent, in metres.</summary>
    private const double Stubbornness = 3;

    /// <summary>With this many enemies around it does not save the Clapper for the ultimate any more.</summary>
    private const int Crowd = 4;

    private readonly Random _random = new(seed);
    private readonly Memory[] _memories = new Memory[Slots];
    private int _target = Nothing;
    private Vector2 _aim;
    private Vector2 _errorBefore;
    private Vector2 _errorAfter;
    private double _errorFor = ErrorSeconds;
    private double _untilFist;
    private double _signFor;

    /// <summary>What the player does in the next step of the fight.</summary>
    public BattleInput Step(double deltaSeconds, Battle battle)
    {
        var isGuarding = false;
        var best = Nothing;
        var leastDistance = double.PositiveInfinity;
        for (var slot = 0; slot < Slots; slot++)
        {
            var sight = Look(battle, slot);
            isGuarding |= Remember(ref _memories[slot], sight, deltaSeconds);
            if (_memories[slot].SeenFor < profile.ReactionSeconds)
            {
                _target = _target == slot ? Nothing : _target;
                continue;
            }

            var distance = sight.Urgency - (slot == _target ? Stubbornness : 0);
            if (distance < leastDistance)
            {
                best = slot;
                leastDistance = distance;
            }
        }

        _target = best;
        MoveHand(deltaSeconds, _target == Nothing ? null : Look(battle, _target).Place);
        var isSigning = ShowSign(deltaSeconds, battle, isGuarding, out var isPressed);
        _untilFist = isGuarding || isSigning ? FistSeconds : _untilFist - deltaSeconds;
        return new BattleInput(Aim(), _target != Nothing && _untilFist <= 0, isGuarding, isPressed);
    }

    /// <summary>What there is to see in a slot: enemies first, then slag, then the boss.</summary>
    private Sight Look(Battle battle, int slot)
    {
        var pace = battle.IsMidnight ? Tuning.MidnightSpeed : 1;
        if (slot < FirstSlag)
        {
            var enemy = battle.Enemies[slot];
            if (!enemy.IsFighting)
            {
                return Sight.None;
            }

            var isAnnouncing = enemy.State == EnemyState.Telegraph;
            var urgency = enemy.Distance - (isAnnouncing ? 4 : 0) - (enemy.Kind == EnemyKind.Carboy ? 3 : 0);
            var hits = isAnnouncing && enemy.Stats.Attack != EnemyAttack.Lob;
            return new Sight(enemy.Generation, enemy.Position, urgency,
                hits ? (enemy.Stats.TelegraphSeconds - enemy.StateSeconds) / pace : double.PositiveInfinity);
        }

        if (slot < ForemanSlot)
        {
            var slag = battle.Projectiles[slot - FirstSlag];
            return slag.IsIncoming ? new Sight(slag.Generation, slag.Position, 9, slag.SecondsLeft / pace) : Sight.None;
        }

        var foreman = battle.Foreman;
        if (!foreman.IsFighting)
        {
            return Sight.None;
        }

        var seesKnuckle = foreman.IsAnnouncingSlam && foreman.StateSeconds >= profile.ReactionSeconds;
        var part = seesKnuckle ? ForemanPart.Knuckle : foreman.IsDoorOpen ? ForemanPart.Door : ForemanPart.Face;
        return new Sight(1, foreman.PlaceOf(part), seesKnuckle ? 5 : 12,
            foreman.IsAnnouncingSlam ? (Foreman.SlamSeconds - foreman.StateSeconds) / pace : double.PositiveInfinity);
    }

    /// <summary>Decides once for every attack whether and when the palm goes up. Returns true while it is up for this one.</summary>
    private bool Remember(ref Memory memory, in Sight sight, double deltaSeconds)
    {
        if (sight.Generation != memory.Generation)
        {
            memory = new Memory { Generation = sight.Generation };
        }

        memory.SeenFor = sight.Generation == Sight.None.Generation ? double.NegativeInfinity : memory.SeenFor + deltaSeconds;
        if (double.IsPositiveInfinity(sight.UntilHit))
        {
            memory.WarnedFor = 0;
            return false;
        }

        if (memory.WarnedFor <= 0)
        {
            memory.WillGuard = _random.NextDouble() < profile.GuardShare;
            memory.Lead = ShortestLead + _random.NextDouble() * 2 * profile.ReactionSeconds;
        }

        memory.WarnedFor += deltaSeconds;
        return memory.WillGuard && memory.WarnedFor >= profile.ReactionSeconds && sight.UntilHit <= memory.Lead;
    }

    /// <summary>The hand eases toward the target, while its error wanders about.</summary>
    private void MoveHand(double deltaSeconds, Vector3? place)
    {
        if (place is { } target)
        {
            var way = target - eye;
            var angles = new Vector2(MathF.Atan2(way.X, -way.Z), MathF.Atan2(way.Y, MathF.Sqrt(way.X * way.X + way.Z * way.Z)));
            _aim = Vector2.Lerp(_aim, angles, (float)(1 - Math.Exp(-4 * deltaSeconds / profile.ReactionSeconds)));
        }

        _errorFor += deltaSeconds;
        if (_errorFor >= ErrorSeconds)
        {
            _errorFor %= ErrorSeconds;
            _errorBefore = _errorAfter;
            // Two numbers that are normally distributed.
            var length = profile.AimError * Math.Sqrt(-2 * Math.Log(1 - _random.NextDouble()));
            var (sin, cos) = Math.SinCos(Math.Tau * _random.NextDouble());
            _errorAfter = new Vector2((float)(length * cos), (float)(length * sin));
        }
    }

    private AimRay Aim()
    {
        // Mixed this way, the error has the same spread at every moment.
        var (after, before) = Math.SinCos(Math.PI / 2 * _errorFor / ErrorSeconds);
        var angles = _aim + (float)before * _errorBefore + (float)after * _errorAfter;
        var (up, flat) = MathF.SinCos(angles.Y);
        var (side, ahead) = MathF.SinCos(angles.X);
        return new AimRay(eye, new Vector3(side * flat, up, -ahead * flat));
    }

    /// <summary>Saves the Clapper for the ultimate, unless there is a crowd, little health, or the last fight.</summary>
    private bool ShowSign(double deltaSeconds, Battle battle, bool isGuarding, out bool isPressed)
    {
        var isLastFight = battle.Foreman.IsFighting;
        // With little health every enemy is a crowd.
        var crowd = battle.Vitals.Pips <= AttackDirector.MercyPips ? 1 : Crowd;
        var isUseful = battle.Clapper.Ready switch
        {
            _ when battle.UltimateLeft > 0 => false,
            PowerKind.Ultimate => isLastFight || battle.EnemiesAlive > 0,
            PowerKind.Special => isLastFight || battle.EnemiesAlive >= crowd,
            _ => false
        };
        _signFor = isUseful && !isGuarding ? _signFor + deltaSeconds : 0;
        isPressed = _signFor >= profile.ReactionSeconds + SignSeconds;
        var isSigning = _signFor >= profile.ReactionSeconds;
        _signFor = isPressed ? 0 : _signFor;
        return isSigning;
    }

    /// <summary>One thing in the street. Urgency is a distance: the smaller, the sooner it is dealt with.</summary>
    private readonly record struct Sight(int Generation, Vector3 Place, double Urgency, double UntilHit)
    {
        public static readonly Sight None = new(0, default, double.PositiveInfinity, double.PositiveInfinity);
    }

    /// <summary>What the player knows about one thing.</summary>
    private struct Memory
    {
        public int Generation;
        public double SeenFor;

        /// <summary>Since when it announces an attack.</summary>
        public double WarnedFor;
        public bool WillGuard;

        /// <summary>How long before the hit the palm goes up.</summary>
        public double Lead;
    }
}
