using System;

namespace NeonSisters.Gestures;

/// <summary>
/// Follows every visible hand from packet to packet (docs/GESTURES.md section 3), so each one keeps its track when
/// hands cross, change their order or drop out for a moment.
/// </summary>
public sealed class HandTracks
{
    public const int None = -1;

    /// <summary>Twice the hands of a packet, so there is always a free place for a new hand.</summary>
    public const int Capacity = 2 * HandFrame.MaxHands;

    /// <summary>A hand further than this from where a track should be (in picture heights) is another hand.</summary>
    public const float SameHandRadius = 0.25f;

    /// <summary>A hand that is this much smaller or bigger than a packet ago is another hand.</summary>
    public const float SameHandSizeShare = 0.6f;

    /// <summary>The same after a gap longer than <see cref="PredictSeconds"/>, when somebody else's hand may be there instead.</summary>
    public const float SameHandSizeShareAfterGap = 0.8f;

    public const double PredictSeconds = 0.1;
    public const double RememberSeconds = 0.5;

    /// <summary>
    /// A hand that is seen again within this time about where one was held still has been up since then: the tracker had
    /// only missed it.
    /// </summary>
    public const double FindAgainSeconds = 5.0;

    /// <summary>Slower than this (in picture heights per second) a hand is held still. An arm that sinks is faster.</summary>
    public const float StillSpeed = 0.4f;

    /// <summary>An arm must look lowered, or raised, for this long before it counts as that.</summary>
    public const double LoweredSeconds = 0.15;

    private const float SpeedShare = 0.5f;

    private readonly Track[] _tracks = new Track[Capacity];
    private readonly float[] _sizes = new float[HandFrame.MaxHands];
    private readonly int[] _trying = new int[HandFrame.MaxHands];
    private readonly int[] _trackOfHand = new int[HandFrame.MaxHands];
    private readonly float[,] _costs = new float[HandFrame.MaxHands, Capacity];
    private int _handCount;
    private float _bestTotal;

    // Places that were never used are the first ones to take.
    public HandTracks() => Array.Fill(_tracks, new Track { SeenAt = double.NegativeInfinity });

    public ref readonly Track this[int track] => ref _tracks[track];

    /// <summary>The track of a hand of the newest packet, or <see cref="None"/> if some of its points are missing.</summary>
    public int OfHand(int hand) => _trackOfHand[hand];

    /// <summary>The hand of the newest packet that is on this track, or <see cref="None"/>.</summary>
    public int HandOn(int track) => track == None ? None : Array.IndexOf(_trackOfHand, track, 0, _handCount);

    public bool IsAlive(int track) => track != None && _tracks[track].IsAlive;

    /// <summary>Ends the tracks of hands that are gone. Call it before <see cref="Match"/>, which may use their places again.</summary>
    /// <param name="now">Packet time in seconds.</param>
    /// <param name="player">The player's own hand counts as lowered when it is gone, so it comes up when it is seen again.</param>
    public void ForgetOld(double now, int player)
    {
        for (var index = 0; index < Capacity; index++)
        {
            ref var track = ref _tracks[index];
            if (track.IsAlive && now - track.SeenAt > RememberSeconds)
            {
                track.IsAlive = false;
                track.UpSince = index == player ? double.PositiveInfinity : track.UpSince;
            }
        }
    }

    /// <summary>Matches the hands of a new packet to the tracks. The two tracks to keep are never given up for a new hand.</summary>
    public void Match(HandFrame frame, double now, int keep, int alsoKeep)
    {
        _handCount = frame.HandCount;
        for (var hand = 0; hand < _handCount; hand++)
        {
            _sizes[hand] = HandGeometry.Size(frame.Hands[hand]);
            for (var track = 0; track < Capacity; track++)
            {
                _costs[hand, track] = Cost(frame.Hands[hand], _sizes[hand], track, now);
            }
        }

        _bestTotal = float.PositiveInfinity;
        TryMatches(0, 0f);
        for (var hand = 0; hand < _handCount; hand++)
        {
            if (_sizes[hand] <= 0f)
            {
                continue;
            }

            if (_trackOfHand[hand] == None)
            {
                _trackOfHand[hand] = StartTrack(frame.Hands[hand], _sizes[hand], now, keep, alsoKeep);
            }

            Move(ref _tracks[_trackOfHand[hand]], frame.Hands[hand], _sizes[hand], now);
        }
    }

    /// <summary>True when a hand on another track was already visible at that time.</summary>
    public bool AnyOtherSince(int track, double time)
    {
        for (var index = 0; index < Capacity; index++)
        {
            if (index != track && _tracks[index].IsAlive && _tracks[index].StartedAt <= time)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>Tries every way to give the hands to the tracks. At most 4 hands, so this stays tiny.</summary>
    private void TryMatches(int hand, float total)
    {
        if (total >= _bestTotal)
        {
            return;
        }

        if (hand == _handCount)
        {
            _bestTotal = total;
            Array.Copy(_trying, _trackOfHand, _handCount);
            return;
        }

        for (var track = 0; track < Capacity; track++)
        {
            if (float.IsFinite(_costs[hand, track]) && Array.IndexOf(_trying, track, 0, hand) < 0)
            {
                _trying[hand] = track;
                TryMatches(hand + 1, total + _costs[hand, track]);
            }
        }

        _trying[hand] = None;
        TryMatches(hand + 1, total + MathF.Sqrt(SameHandRadius));
    }

    /// <summary>
    /// The square root of the distance. With the plain distance, "one hand stood still and one jumped" and "both moved
    /// half of the way" cost the same when all of it lies on one line, and hands that pass each other changed places.
    /// </summary>
    private float Cost(HandSample hand, float size, int index, double now)
    {
        ref readonly var track = ref _tracks[index];
        var share = now - track.SeenAt > PredictSeconds ? SameHandSizeShareAfterGap : SameHandSizeShare;
        if (!track.IsAlive || !IsAboutAsBig(track, size, share))
        {
            return float.PositiveInfinity;
        }

        var distance = Distance(track, hand, (float)Math.Min(now - track.SeenAt, PredictSeconds));
        return distance < SameHandRadius ? MathF.Sqrt(distance) : float.PositiveInfinity;
    }

    /// <summary>A hand that the tracker had only missed gets its old track back, and every other one starts a new track.</summary>
    private int StartTrack(HandSample hand, float size, double now, int keep, int alsoKeep)
    {
        var lost = FindLost(hand, size, now);
        var isLowered = HandGeometry.IsLowered(hand, lost != None && _tracks[lost].IsLowered);
        var upSince = lost == None ? now : Math.Min(now, _tracks[lost].UpSince);
        var index = lost == None ? FindFree(keep, alsoKeep) : lost;
        _tracks[index] = new Track
        {
            IsAlive = true,
            StartedAt = now,
            SeenAt = now,
            IsLowered = isLowered,
            UpSince = isLowered ? double.PositiveInfinity : upSince
        };
        return index;
    }

    /// <summary>The place that has not been used for the longest time, but none that has a hand in this packet.</summary>
    private int FindFree(int keep, int alsoKeep)
    {
        var free = None;
        for (var index = 0; index < Capacity; index++)
        {
            var isInUse = index == keep || index == alsoKeep || HandOn(index) != None;
            if (!isInUse && (free == None || _tracks[index].SeenAt < _tracks[free].SeenAt))
            {
                free = index;
            }
        }

        return free;
    }

    /// <summary>The track that this hand had before the tracker lost it, or <see cref="None"/>. Only for hands that were held still.</summary>
    private int FindLost(HandSample hand, float size, double now)
    {
        var last = None;
        for (var index = 0; index < Capacity; index++)
        {
            ref readonly var track = ref _tracks[index];
            if (!track.IsAlive
                && now - track.SeenAt <= FindAgainSeconds
                && MathF.Sqrt(track.SpeedX * track.SpeedX + track.SpeedY * track.SpeedY) < StillSpeed
                && IsAboutAsBig(track, size, SameHandSizeShareAfterGap)
                && Distance(track, hand, 0f) < SameHandRadius
                && (last == None || track.SeenAt > _tracks[last].SeenAt))
            {
                last = index;
            }
        }

        return last;
    }

    private static bool IsAboutAsBig(in Track track, float size, float share) =>
        MathF.Min(size, track.Size) >= share * MathF.Max(size, track.Size);

    /// <summary>From where the track should be that many seconds after it was seen last, in picture heights.</summary>
    private static float Distance(in Track track, HandSample hand, float ahead)
    {
        var dx = AcrossHeights(hand) - (track.X + track.SpeedX * ahead);
        var dy = hand.Y(GestureMath.MiddleKnuckle) - (track.Y + track.SpeedY * ahead);
        return MathF.Sqrt(dx * dx + dy * dy);
    }

    private static void Move(ref Track track, HandSample hand, float size, double now)
    {
        var x = AcrossHeights(hand);
        var y = hand.Y(GestureMath.MiddleKnuckle);
        var elapsed = (float)(now - track.SeenAt);
        if (elapsed > 0f)
        {
            track.SpeedX += ((x - track.X) / elapsed - track.SpeedX) * SpeedShare;
            track.SpeedY += ((y - track.Y) / elapsed - track.SpeedY) * SpeedShare;
        }

        // Of a gap only a tenth of a second counts, so a single odd packet after it is no lowered arm.
        track.SteadySince += Math.Max(0, now - track.SeenAt - PredictSeconds);
        track.X = x;
        track.Y = y;
        track.Size = size;
        track.SeenAt = now;
        ReadArm(ref track, HandGeometry.IsLowered(hand, track.IsLowered), now);
    }

    /// <summary>Debounced, because a hand that points at the camera or sideways is easily misread for a packet or two.</summary>
    private static void ReadArm(ref Track track, bool looksLowered, double now)
    {
        if (looksLowered == track.IsLowered)
        {
            track.SteadySince = now;
        }
        else if (now - track.SteadySince >= LoweredSeconds)
        {
            track.IsLowered = looksLowered;
            track.UpSince = looksLowered ? double.PositiveInfinity : track.SteadySince;
            track.SteadySince = now;
        }
    }

    private static float AcrossHeights(HandSample hand) => hand.X(GestureMath.MiddleKnuckle) * HandGeometry.PictureAspect;

    /// <summary>Place, speed and size in picture heights, so left-right and up-down measure the same.</summary>
    public struct Track
    {
        public bool IsAlive { get; internal set; }
        public float X { get; internal set; }
        public float Y { get; internal set; }
        public float Size { get; internal set; }

        /// <summary>When the hand came into the picture.</summary>
        public double StartedAt { get; internal set; }

        public double SeenAt { get; internal set; }

        /// <summary>The arm hangs down.</summary>
        public bool IsLowered { get; internal set; }

        /// <summary>When the hand came up. Infinite while the arm hangs down.</summary>
        public double UpSince { get; internal set; }

        /// <summary>When the arm last looked the way it counts: lowered or up.</summary>
        internal double SteadySince;
        internal float SpeedX;
        internal float SpeedY;
    }
}
