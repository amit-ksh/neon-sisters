using System;
using System.Collections.Generic;
using NeonSisters.Gestures;
using Xunit;

namespace NeonSisters.Tests;

public class TrackerHealthTests
{
    private const double Frame = 1 / 50.0;

    /// <summary>A pretend tracker process. Lives and Sends say how long after each start it runs and sends packets.</summary>
    private sealed class World
    {
        private readonly RestartPolicy _policy = new();
        private double _startedAt = double.NaN;
        private double _now;
        private bool _running;

        public double Lives { get; set; }
        public double Sends { get; init; }
        public bool SomebodyElseSends { get; set; }
        public List<double> Starts { get; } = new();
        public List<double> Stops { get; } = new();

        public void Run(double seconds)
        {
            for (var end = _now + seconds; _now < end; _now += Frame)
            {
                _running &= _now - _startedAt < Lives;
                if (SomebodyElseSends || (_running && _now - _startedAt < Sends))
                {
                    _policy.PacketArrived();
                }

                switch (_policy.Update(Frame, () => _running))
                {
                    case RestartAction.Start:
                        Starts.Add(_now);
                        _startedAt = _now;
                        _running = true;
                        break;
                    case RestartAction.Stop:
                        Stops.Add(_now);
                        _running = false;
                        break;
                }
            }
        }
    }

    [Fact]
    public void PausesGrowAndTryingNeverEnds()
    {
        var world = new World { Lives = 0.01 };
        world.Run(200);
        Assert.InRange(world.Starts[0], 0.9, 1.1);
        // Every try dies at once; noticing it takes up to a second, then the pause counts.
        var expected = new[] { 1.0, 3, 10, 30, 30, 30 };
        for (var index = 0; index < expected.Length; index++)
        {
            Assert.InRange(world.Starts[index + 1] - world.Starts[index], expected[index] + 0.9, expected[index] + 1.2);
        }
    }

    [Fact]
    public void HalfAMinuteOfHealthMakesTheNextStartQuickAgain()
    {
        var world = new World { Lives = 29, Sends = 99 };
        world.Run(63);
        world.Lives = 31;
        world.Run(200);
        // The first pause is 1 s, the second 3 s (too short a life), from then on 1 s again.
        Assert.InRange(world.Starts[1] - world.Starts[0] - 29, 1, 2.1);
        Assert.InRange(world.Starts[2] - world.Starts[1] - 29, 3, 4.1);
        Assert.InRange(world.Starts[3] - world.Starts[2] - 31, 1, 2.1);
        Assert.InRange(world.Starts[4] - world.Starts[3] - 31, 1, 2.1);
    }

    [Theory]
    [InlineData(10, 15, 16.1)]
    [InlineData(0, 30, 31.1)]
    public void SilentTrackerIsStopped(double sends, double from, double to)
    {
        var world = new World { Lives = 999, Sends = sends };
        world.Run(33);
        Assert.InRange(world.Stops[0] - world.Starts[0], from - Frame, to);
        Assert.Single(world.Starts.FindAll(start => start < world.Stops[0]));
    }

    [Fact]
    public void NoSecondTrackerWhileSomebodyRunsOneByHand()
    {
        var world = new World { SomebodyElseSends = true };
        world.Run(20);
        Assert.Empty(world.Starts);
        world.SomebodyElseSends = false;
        world.Run(2.5);
        Assert.Single(world.Starts);
    }

    [Theory]
    [InlineData(11, true)]
    [InlineData(12, false)]
    [InlineData(30, false)]
    [InlineData(0, false)]
    public void SlowCameraIsNoticedAfterThreeSeconds(int perSecond, bool isLow)
    {
        var rate = new PacketRate();
        void Second()
        {
            for (var packet = 0; packet < perSecond; packet++)
            {
                rate.Add();
            }

            rate.Update(1);
        }

        Second();
        Second();
        Assert.False(rate.IsLow);
        Second();
        Assert.Equal(isLow, rate.IsLow);
        Assert.Equal(perSecond, rate.PerSecond);
    }

    [Fact]
    public void ClockNeverRunsBackwardsWhenTheTrackerRestarts()
    {
        var clock = new PacketClock();
        clock.Advance(50_000);
        var before = clock.Advance(50_033);
        var after = clock.Advance(0);
        Assert.Equal(0.033, before, 6);
        Assert.InRange(after - before, 0.01, 0.1);
        Assert.Equal(0.033, clock.Advance(33) - after, 6);
        Assert.InRange(clock.Advance(600_000) - after, 0.9, 1.1);
    }

    [Fact]
    public void FollowerMovesOnEveryFrameAndIsTheSameAtEveryFrameRate()
    {
        static double Travel(int framesPerSecond)
        {
            var follower = new AimFollower();
            follower.SetTarget(0, 0);
            follower.SetTarget(1, 0);
            for (var frame = 0; frame < framesPerSecond / 20; frame++)
            {
                var before = follower.X;
                follower.Step(1.0 / framesPerSecond);
                Assert.True(follower.X > before);
            }

            return follower.X;
        }

        // 30 per second: after 0.05 s, 1 - e^-1.5 of the way.
        Assert.Equal(1 - Math.Exp(-1.5), Travel(60), 6);
        Assert.Equal(Travel(60), Travel(120), 6);
    }
}
