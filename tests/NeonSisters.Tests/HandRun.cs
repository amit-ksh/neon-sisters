using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NeonSisters.Gestures;

namespace NeonSisters.Tests;

/// <summary>Plays packets through a <see cref="HandPipeline"/> the way the game does, frame by frame, and remembers what came out.</summary>
internal sealed class HandRun
{
    private readonly double _frameSeconds;
    private double _now;

    public HandRun(double framesPerSecond = 60) => _frameSeconds = 1 / framesPerSecond;

    public HandPipeline Pipeline { get; } = new();
    public List<Moment> Moments { get; } = new();

    public int ShootPresses => Moments.Count(m => m.ShootPressed);
    public int Specials => Moments.Count(m => m.SpecialPressed);

    /// <summary>Plays a recording from tests/fixtures. every = 2 turns its 30 packets per second into 15.</summary>
    public static HandRun PlayFile(string name, int every)
    {
        var run = new HandRun();
        var packets = new List<HandFrame>();
        foreach (var line in File.ReadLines(TestHands.DataPath(Path.Combine("fixtures", name + ".jsonl"))))
        {
            var frame = new HandFrame();
            if (PacketParser.TryParse(System.Text.Encoding.UTF8.GetBytes(line), frame))
            {
                packets.Add(frame);
            }
        }

        run.Play(packets.Where((_, index) => index % every == 0), packets[^1].TimestampMs / 1000.0 + 0.5);
        return run;
    }

    /// <summary>Shows the same hands for a while. The clock goes on from the last call.</summary>
    public HandRun Show(double seconds, double packetsPerSecond, params TestHand[] hands) =>
        Show(seconds, packetsPerSecond, _ => hands);

    /// <summary>Asks for the hands of every packet; the argument is the time since the start of this call.</summary>
    public HandRun Show(double seconds, double packetsPerSecond, Func<double, TestHand[]> hands)
    {
        var start = _now;
        var count = (int)Math.Round(seconds * packetsPerSecond);
        Play(Enumerable.Range(0, count).Select(i => TestHands.FrameAt(start + i / packetsPerSecond, hands(i / packetsPerSecond))), start + seconds);
        return this;
    }

    /// <summary>No packets at all.</summary>
    public HandRun Wait(double seconds)
    {
        Play(Array.Empty<HandFrame>(), _now + seconds);
        return this;
    }

    public IEnumerable<Moment> Between(double from, double to) => Moments.Where(m => m.Time >= from && m.Time < to);

    /// <summary>Time of the first moment that fits, or NaN.</summary>
    public double FirstTime(Func<Moment, bool> fits, double from = 0) =>
        Moments.Where(m => m.Time >= from && fits(m)).Select(m => m.Time).DefaultIfEmpty(double.NaN).First();

    private void Play(IEnumerable<HandFrame> packets, double until)
    {
        var waiting = new Queue<HandFrame>(packets);
        while (_now < until - 1e-9)
        {
            while (waiting.TryPeek(out var next) && next.TimestampMs / 1000.0 <= _now + 1e-9)
            {
                Pipeline.AddPacket(waiting.Dequeue());
            }

            Pipeline.Step(_frameSeconds);
            Moments.Add(new Moment(_now, Pipeline.AimX, Pipeline.AimY, Pipeline.Gesture, Pipeline.ShootPressed, Pipeline.ShootHeld,
                Pipeline.ShieldHeld, Pipeline.SpecialPressed, Pipeline.Reading.IsTracked));
            Pipeline.ClearPresses();
            _now += _frameSeconds;
        }
    }

    internal readonly record struct Moment(double Time, double AimX, double AimY, GestureKind Gesture, bool ShootPressed, bool ShootHeld,
        bool ShieldHeld, bool SpecialPressed, bool IsTracked);
}
