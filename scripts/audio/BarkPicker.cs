using System;
using System.Collections.Generic;
using NeonSisters.Gameplay;

namespace NeonSisters.Audio;

/// <summary>
/// Decides whether a sister speaks, and which line (docs/AUDIO.md section 4): one voice at a time, time to breathe
/// between two lines, and every line of a kind once before one comes again. The greeting of a fight only waits until
/// nobody speaks: a visitor who chooses fast would never hear it.
/// </summary>
public sealed class BarkPicker
{
    /// <summary>From the end of a line to the next one.</summary>
    public const double QuietSeconds = 4.0;

    /// <summary>Not every step of the multiplier is worth a word.</summary>
    public const double ShootChance = 0.25;

    private readonly Random _random;
    private readonly Dictionary<(SisterId, BarkKind), Bag> _bags = [];
    private double _speaksUntil = double.NegativeInfinity;

    public BarkPicker(Random random) => _random = random;

    /// <summary>These are said even when somebody is speaking.</summary>
    public static bool Interrupts(BarkKind kind) => kind is BarkKind.Special or BarkKind.Ultimate or BarkKind.Win or BarkKind.Lose;

    public bool IsSpeaking(double now) => now < _speaksUntil;

    /// <summary>The line to say now, or null. Call <see cref="Begin"/> when it is really said.</summary>
    public Bark? Ask(SisterId sister, BarkKind kind, double now)
    {
        var wait = Interrupts(kind) ? double.NegativeInfinity : kind == BarkKind.Start ? 0 : QuietSeconds;
        if (now < _speaksUntil + wait || kind == BarkKind.Shoot && _random.NextDouble() >= ShootChance)
        {
            return null;
        }

        return kind == BarkKind.Select && BagOf(sister, kind).IsUsedUp ? null : Next(sister, kind);
    }

    /// <summary>The other sister's answer, whatever was said before it.</summary>
    public Bark Next(SisterId sister, BarkKind kind) => BarkTable.Of(sister, kind)[BagOf(sister, kind).Draw(_random)];

    private Bag BagOf(SisterId sister, BarkKind kind)
    {
        if (!_bags.TryGetValue((sister, kind), out var bag))
        {
            _bags.Add((sister, kind), bag = new Bag());
        }

        return bag;
    }

    public void Begin(double now, double length) => _speaksUntil = now + length;

    /// <summary>A line was cut off: nobody has said anything.</summary>
    public void Hush() => _speaksUntil = double.NegativeInfinity;

    /// <summary>The next visitor may hear every select line once more (docs/BOOTH.md section 4).</summary>
    public void AwaitVisitor()
    {
        Hush();
        _bags.Remove((SisterId.Tansy, BarkKind.Select));
        _bags.Remove((SisterId.Oda, BarkKind.Select));
    }

    private sealed class Bag
    {
        private readonly int[] _order = new int[BarkTable.LinesPerKind];
        private int _left;
        private int _last = -1;

        public bool IsUsedUp => _left == 0 && _last >= 0;

        public int Draw(Random random)
        {
            if (_left == 0)
            {
                Fill(random);
            }

            return _last = _order[--_left];
        }

        private void Fill(Random random)
        {
            for (var index = 0; index < _order.Length; index++)
            {
                _order[index] = index;
            }

            random.Shuffle(_order);
            _left = _order.Length;
            // The first of the new round is not the last of the old one.
            if (_order[^1] == _last)
            {
                (_order[0], _order[^1]) = (_order[^1], _order[0]);
            }
        }
    }
}
