using System;

namespace NeonSisters.Gestures;

/// <summary>
/// Keeps an <see cref="ActiveZone"/> where the hand with the aim is, and remembers the player's own zone while somebody
/// else fills in (docs/GESTURES.md section 3).
/// </summary>
public sealed class ZoneFollower
{
    /// <summary>
    /// A hand that comes up is often still on its way. Only after this time the zone starts to follow it, or moves to it
    /// if it stays somewhere else, for example because the player changed hands.
    /// </summary>
    public const double SettleSeconds = 0.5;

    /// <summary>A hand that was missing for longer than this may have been below the picture, and comes up again.</summary>
    public const double MissingSeconds = 0.15;

    private bool _isPlayers = true;
    private bool _isSettling;
    private double _settledAt;
    private double _updatedAt;
    private double _draggedAt = double.NegativeInfinity;
    private ActiveZone _beforeDrag;
    private double _x;
    private double _y;
    private LostHand? _lost;
    private ActiveZone _playersZone;

    public ZoneFollower(ActiveZone zone) => Place(zone);

    public ActiveZone Zone { get; private set; }

    /// <summary>Where the player's own hand plays, also while another one has the aim.</summary>
    public ActiveZone PlayersZone => _isPlayers ? Zone : _playersZone;

    /// <summary>Puts the zone somewhere else.</summary>
    public void Place(ActiveZone zone)
    {
        Zone = zone;
        _playersZone = zone;
        _lost = null;
        _isSettling = false;
        _draggedAt = double.NegativeInfinity;
    }

    /// <summary>
    /// Another hand has the aim now, which came up at that time. It starts with the player's zone, so the player's own
    /// hand finds it as it left it.
    /// </summary>
    public void Start(double upSince)
    {
        Release();
        _playersZone = PlayersZone;
        Zone = _playersZone;
        Settle(upSince);
    }

    /// <summary>Call for every packet with the hand that has the aim.</summary>
    public void Update(HandReading reading, bool isPlayers, double seconds)
    {
        _isPlayers = isPlayers;
        if (seconds - _updatedAt > MissingSeconds && !_isSettling)
        {
            Release();
            Settle(seconds);
        }

        _updatedAt = seconds;
        if (reading.IsLowered)
        {
            Release();
            Settle(seconds);
        }
        else if (!_isSettling)
        {
            Follow(reading, seconds);
        }
        else if (seconds >= _settledAt)
        {
            _isSettling = false;
            Zone = _lost is { } lost && lost.IsStillThere(reading) ? lost.Zone : Zone.Reaching(reading.X, reading.Y);
            _lost = isPlayers ? null : _lost;
        }

        (_x, _y) = (reading.X, reading.Y);
    }

    /// <summary>
    /// The hand is lowered, gone or replaced. An arm that sinks drags the zone along until then. That is undone, so the
    /// aim fits again when the arm comes back up.
    /// </summary>
    public void Release()
    {
        if (_updatedAt - _draggedAt <= SettleSeconds)
        {
            _lost = _isPlayers ? new LostHand(Zone, _x, _y) : _lost;
            Zone = _beforeDrag;
        }

        _draggedAt = double.NegativeInfinity;
    }

    private void Settle(double since)
    {
        _isSettling = true;
        _settledAt = since + SettleSeconds;
    }

    private void Follow(HandReading reading, double seconds)
    {
        var next = Zone.Follow(reading.X, reading.Y);
        if (next == Zone)
        {
            return;
        }

        _beforeDrag = seconds - _draggedAt > SettleSeconds ? Zone : _beforeDrag;
        _draggedAt = seconds;
        Zone = next;
    }

    /// <summary>
    /// Where the player's hand was seen last, and the zone it had dragged there. A hand that the tracker only missed is
    /// still there, and then nothing is undone.
    /// </summary>
    private readonly record struct LostHand(ActiveZone Zone, double X, double Y)
    {
        public bool IsStillThere(HandReading hand) =>
            Math.Abs(hand.X - X) <= ActiveZone.Slack * Zone.Width && Math.Abs(hand.Y - Y) <= ActiveZone.Slack * Zone.Height;
    }
}
