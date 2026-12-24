using System;

namespace NeonSisters.Gestures;

/// <summary>
/// Decides which of the visible hands has the aim (docs/GESTURES.md section 3). Before calibration that hand is the
/// player's. After it one hand is the player's until another one takes its place, and all others only fill in for it.
/// </summary>
public sealed class PrimaryHandSelector
{
    public const int NoHand = HandTracks.None;

    /// <summary>A hand at least this big, compared to the player's, can be the player's own.</summary>
    public const float OwnHandShare = 0.8f;

    /// <summary>Hands smaller than this, compared to the player's, belong to people further back.</summary>
    public const float MinimumSizeShare = 0.6f;

    /// <summary>The tracker may miss the followed hand for this long before another one takes over.</summary>
    public const double DropOutSeconds = 0.1;

    /// <summary>
    /// For this long after the player's hand was up, only hands near the player's zone count, then hands anywhere. The
    /// distance is to the side of the zone's middle.
    /// </summary>
    public const double NearZoneSeconds = 1.5;
    public const double NearZoneWidths = 1.5;

    /// <summary>Before calibration a hand that is this much bigger takes over.</summary>
    public const float ClearlyBiggerFactor = 1.4f;

    /// <summary>For this long another hand must have the better claim before it takes over.</summary>
    public const double TakeOverSeconds = 0.3;

    /// <summary>How far to the side of the zone's middle (in zone widths) the player's hand is known again.</summary>
    public const double ComeBackWidths = 1.0;

    /// <summary>
    /// When the player's hand has not been up for this long, whoever plays now is the player. When no hand with the aim
    /// was up for this long, a hanging arm no longer counts as a hand.
    /// </summary>
    public const double GoneSeconds = 5.0;

    /// <summary>
    /// Who changes hands raises the new one first and then lowers the old one. A hand that came up at most this long
    /// before the player's went down still counts as one that came up afterwards.
    /// </summary>
    public const double ChangeHandsSeconds = 0.8;

    private const double SizeMemorySeconds = 1.0;

    private readonly HandTracks _tracks = new();
    private readonly double[] _betterSince = new double[HandTracks.Capacity];
    private int _followed = NoHand;
    private int _player = NoHand;
    private double _playerSeenAt = double.NegativeInfinity;
    private double _playerUpAt = double.NegativeInfinity;
    private double _followedUpAt = double.PositiveInfinity;
    private float _playerSize;
    private bool _isCalibrated;
    private bool _looksForPalm;
    private double? _looksSince;
    private ActiveZone _playersZone;

    /// <summary>In front of the attract screen a raised palm comes before all other hands, however big they are.</summary>
    public bool LooksForPalm
    {
        get => _looksForPalm;
        set
        {
            _looksSince = value && !_looksForPalm ? null : _looksSince;
            _looksForPalm = value;
        }
    }

    /// <summary>The followed hand came up since <see cref="LooksForPalm"/> was set.</summary>
    public bool CameUpWhileLooking => _tracks.IsAlive(_followed) && CameUpToStart(_tracks[_followed]);

    /// <summary>True when the last <see cref="Select"/> chose another hand than the one before.</summary>
    public bool FollowedChanged { get; private set; }

    /// <summary>When the hand that is followed came up, which can be long before it was chosen. Infinite for a hanging arm.</summary>
    public double FollowedUpSince => _tracks.IsAlive(_followed) ? _tracks[_followed].UpSince : double.PositiveInfinity;

    /// <summary>The hand that is followed is the player's and not one that only fills in.</summary>
    public bool FollowsPlayer => IsPlayers(_followed);

    /// <summary>The arm that is followed hangs down.</summary>
    public bool IsLowered => _tracks.IsAlive(_followed) && _tracks[_followed].IsLowered;

    /// <summary>The size of the player's hand as it is remembered.</summary>
    public float PlayerHandSize => _playerSize;

    /// <summary>
    /// False while a hand has the aim that only fills in and was up before the player's went down: a glass in the other
    /// hand, or a neighbour. A calibration belongs to the player.
    /// </summary>
    public bool MayCalibrate => _followed == NoHand || FollowsPlayer || CameUpSince(_tracks[_followed]);

    /// <summary>Makes the hand that is followed now the player's.</summary>
    public void Calibrate(float handSize)
    {
        _isCalibrated = true;
        _playerSize = handSize;
        _player = _followed;
    }

    /// <summary>Anybody can be the player again.</summary>
    public void ForgetPlayer() => _isCalibrated = false;

    /// <summary>Returns the index of the hand that has the aim in this packet, or <see cref="NoHand"/>.</summary>
    /// <param name="frame">The new packet.</param>
    /// <param name="playersZone">Where the player's own hand plays, so where it is expected after a loss.</param>
    /// <param name="now">Packet time in seconds.</param>
    public int Select(HandFrame frame, ActiveZone playersZone, double now)
    {
        FollowedChanged = false;
        _playersZone = playersZone;
        _looksSince ??= now;
        _tracks.ForgetOld(now, _player);
        _followed = _tracks.IsAlive(_followed) ? _followed : NoHand;
        _player = _tracks.IsAlive(_player) ? _player : NoHand;
        _tracks.Match(frame, now, _followed, _player);
        var hand = _tracks.HandOn(_followed);
        if (IsPlayerBack(now))
        {
            hand = Follow(_tracks.HandOn(_player));
        }
        else
        {
            hand = hand == NoHand ? FindAnother(frame, now) : GiveWay(frame, hand, now);
        }

        RememberPlayer(now);
        if (IsLowered && now - _followedUpAt > GoneSeconds)
        {
            // Nobody who still plays lets the arm hang for so long.
            _followed = NoHand;
            return NoHand;
        }

        return hand;
    }

    /// <summary>
    /// The player's own hand has come up again while another one has the aim. If the tracker had only missed it, it has
    /// been up for long and gets the aim at once.
    /// </summary>
    private bool IsPlayerBack(double now) =>
        !FollowsPlayer && _tracks.HandOn(_player) != NoHand && now - _tracks[_player].UpSince >= TakeOverSeconds;

    /// <summary>The followed hand is missing: a short gap changes nothing, then another hand may go on.</summary>
    private int FindAnother(HandFrame frame, double now)
    {
        if (_followed == NoHand)
        {
            return Follow(BestHand(frame, 0f, now));
        }

        var lostAt = _tracks[_followed].SeenAt;
        if (now - lostAt < DropOutSeconds)
        {
            return NoHand;
        }

        var best = BestHand(frame, _isCalibrated ? OwnHandShare * _playerSize : 0f, now);
        var isBack = best != NoHand && CameBack(_tracks[_tracks.OfHand(best)]);
        return isBack || !_tracks.AnyOtherSince(_followed, lostAt) ? Follow(best) : NoHand;
    }

    /// <summary>The followed hand gives way to one that has had the better claim for a moment.</summary>
    private int GiveWay(HandFrame frame, int hand, double now)
    {
        var best = NoHand;
        for (var other = 0; other < frame.HandCount; other++)
        {
            var index = _tracks.OfHand(other);
            if (other == hand || index == HandTracks.None)
            {
                continue;
            }

            ref readonly var track = ref _tracks[index];
            if (!IsBetter(frame, other, hand, now))
            {
                _betterSince[index] = double.PositiveInfinity;
                continue;
            }

            // Another hand may have used this place before.
            var since = _betterSince[index] < track.StartedAt ? double.PositiveInfinity : _betterSince[index];
            _betterSince[index] = Math.Min(since, now);
            if (now - _betterSince[index] >= TakeOverSeconds && (best == NoHand || IsStronger(frame, other, best)))
            {
                best = other;
            }
        }

        return best == NoHand ? hand : Follow(best);
    }

    private int Follow(int hand)
    {
        if (hand == NoHand)
        {
            return NoHand;
        }

        FollowedChanged = true;
        _followed = _tracks.OfHand(hand);
        Array.Fill(_betterSince, double.PositiveInfinity);
        return hand;
    }

    /// <summary>True when the other hand should have the aim instead of the followed one.</summary>
    private bool IsBetter(HandFrame frame, int other, int hand, double now)
    {
        ref readonly var candidate = ref _tracks[_tracks.OfHand(other)];
        ref readonly var followed = ref _tracks[_followed];
        if (!_isCalibrated)
        {
            var claim = Claim(frame, other) - Claim(frame, hand);
            return claim > 0 || (claim == 0 && candidate.Size >= ClearlyBiggerFactor * followed.Size);
        }

        if (!CanBePlayer(candidate, now))
        {
            return false;
        }

        if (followed.IsLowered)
        {
            return true;
        }

        if (FollowsPlayer)
        {
            return false;
        }

        // Some hands only fill in. One that was already up while the player's was, or is up somewhere else, gives way to
        // one that comes back, and one that is too small gives way to every hand of the right size.
        return CameBack(followed) == CameBack(candidate) ? !IsOwnSize(followed) && IsOwnSize(candidate) : CameBack(candidate);
    }

    private int BestHand(HandFrame frame, float minimumSize, double now)
    {
        var best = NoHand;
        for (var hand = 0; hand < frame.HandCount; hand++)
        {
            var index = _tracks.OfHand(hand);
            if (index != HandTracks.None
                && _tracks[index].Size >= minimumSize
                && (!_isCalibrated || IsPlayers(index) || CanBePlayer(_tracks[index], now))
                && (best == NoHand || IsStronger(frame, hand, best)))
            {
                best = hand;
            }
        }

        return best;
    }

    private bool IsStronger(HandFrame frame, int hand, int than)
    {
        var claim = Claim(frame, hand) - Claim(frame, than);
        return claim > 0 || (claim == 0 && _tracks[_tracks.OfHand(hand)].Size > _tracks[_tracks.OfHand(than)].Size);
    }

    /// <summary>
    /// 0 for an arm that hangs down, 1 for a hand that is up, 2 for the one that is waited for: a raised palm in front of
    /// the attract screen, later the player's hand that comes back. A palm that was up before the attract screen is the
    /// last player's, so 3 for one that came up since.
    /// </summary>
    private int Claim(HandFrame frame, int hand)
    {
        ref readonly var track = ref _tracks[_tracks.OfHand(hand)];
        if (track.IsLowered)
        {
            return 0;
        }

        if (LooksForPalm && HandReading.Of(frame.Hands[hand]).IsRaisedPalm)
        {
            return CameUpToStart(track) ? 3 : 2;
        }

        return CameBack(track) ? 2 : 1;
    }

    private bool CameUpToStart(in HandTracks.Track track) =>
        LooksForPalm && !double.IsPositiveInfinity(track.UpSince) && track.UpSince > _looksSince;

    private bool IsPlayers(int track) => track != NoHand && track == _player;

    private bool IsOwnSize(in HandTracks.Track track) => track.Size >= OwnHandShare * _playerSize;

    private bool CanBePlayer(in HandTracks.Track track, double now) =>
        !track.IsLowered
        && track.Size >= MinimumSizeShare * _playerSize
        && (now - _playerUpAt > NearZoneSeconds || WidthsBesideZone(track) <= NearZoneWidths);

    /// <summary>A hand that came up since the player's went down, and is where the player plays.</summary>
    private bool CameBack(in HandTracks.Track track) =>
        _isCalibrated && CameUpSince(track) && WidthsBesideZone(track) <= ComeBackWidths;

    private bool CameUpSince(in HandTracks.Track track) => track.UpSince > _playerUpAt - ChangeHandsSeconds;

    /// <summary>
    /// How far the hand is to the side of the middle of the player's zone, in zone widths. How high it is says nothing: a
    /// hand that comes up is seen at the lower edge of the picture first.
    /// </summary>
    private double WidthsBesideZone(in HandTracks.Track track) =>
        Math.Abs(track.X / HandGeometry.PictureAspect - _playersZone.CenterX) / _playersZone.Width;

    /// <summary>
    /// Keeps the size of the player's hand up to date and hands its place on: at once to a hand that came up afterwards
    /// where the player plays, otherwise to whoever plays when the player's own has not been up for long.
    /// </summary>
    private void RememberPlayer(double now)
    {
        if (!_isCalibrated)
        {
            _player = _followed;
        }
        else if (_followed != NoHand && !FollowsPlayer && !IsLowered)
        {
            ref readonly var heir = ref _tracks[_followed];
            var isPlayersOther = _player == NoHand && IsOwnSize(heir) && CameBack(heir);
            _player = isPlayersOther || now - _playerUpAt > GoneSeconds ? _followed : _player;
        }

        // An arm that hangs from the first packet on counts from there.
        _followedUpAt = IsLowered ? Math.Min(_followedUpAt, now) : now;
        if (_player == NoHand || _tracks.HandOn(_player) == NoHand)
        {
            return;
        }

        ref readonly var track = ref _tracks[_player];
        if (!track.IsLowered)
        {
            _playerSize += (track.Size - _playerSize) * (float)(1 - Math.Exp((_playerSeenAt - now) / SizeMemorySeconds));
            _playerUpAt = now;
        }

        _playerSeenAt = now;
    }
}
