using System;
using System.Numerics;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>What is left of broken machines: lumps that fly, bounce twice on the street and are gone. Without allocations.</summary>
public sealed class ScrapPile
{
    public const int Capacity = 72;
    public const int Shapes = 4;
    public const double LifeSeconds = 1.3;
    public const double ShrinkSeconds = 0.25;

    private const float Gravity = 14f;
    private const float Bounce = 0.42f;
    private const float Friction = 0.6f;
    private const float RestingHeight = 0.08f;

    private readonly Random _random = new(20);
    private readonly Scrap[] _scraps = new Scrap[Capacity];
    private int _next;
    private float? _beatsPassed;

    public ReadOnlySpan<Scrap> Scraps => _scraps;

    /// <param name="place">Where the machine broke, as the fight sees it: without the ramp.</param>
    /// <param name="count">Number of lumps.</param>
    /// <param name="colour">On the screen, 0 to 1.</param>
    /// <param name="speed">Metres a second, sideways and upwards.</param>
    /// <param name="size">1 is about 0.3 m.</param>
    public void Break(Vector3 place, int count, Vector3 colour, float speed = 4f, float size = 1f)
    {
        place.Y += RoadRide.Rise(_beatsPassed ?? 0, -place.Z);
        for (var number = 0; number < count; number++)
        {
            var way = MathF.Tau * (number + Next(-0.3f, 0.3f)) / count;
            _scraps[_next] = new Scrap
            {
                Shape = number % Shapes,
                Colour = colour * Next(0.8f, 1.15f),
                Place = place,
                // More to the sides than towards the viewer.
                Velocity = new Vector3(MathF.Cos(way) * speed * Next(0.6f, 1.1f), speed * Next(0.7f, 1.3f), MathF.Sin(way) * speed * 0.4f),
                Axis = Vector3.Normalize(new Vector3(Next(-1, 1), Next(-1, 1), 0.4f)),
                Angle = Next(0, MathF.Tau),
                Spin = Next(5, 12),
                Size = size * Next(0.75f, 1.3f),
                SecondsLeft = LifeSeconds * Next(0.8f, 1.1f)
            };
            _next = (_next + 1) % Capacity;
        }
    }

    /// <param name="deltaSeconds">Time since the last step.</param>
    /// <param name="beatsPassed">Where the player stands on the road. The lumps lie on the road and stay behind.</param>
    public void Step(double deltaSeconds, float beatsPassed)
    {
        var seconds = (float)deltaSeconds;
        var before = _beatsPassed ?? beatsPassed;
        var ride = new Vector3(0, RoadRide.Climb(before) - RoadRide.Climb(beatsPassed), RoadRide.Metres(beatsPassed) - RoadRide.Metres(before));
        _beatsPassed = beatsPassed;
        for (var index = 0; index < Capacity; index++)
        {
            ref var scrap = ref _scraps[index];
            if (!scrap.IsVisible)
            {
                continue;
            }

            scrap.SecondsLeft -= deltaSeconds;
            scrap.Velocity.Y -= Gravity * seconds;
            scrap.Place += scrap.Velocity * seconds + ride;
            scrap.Angle += scrap.Spin * seconds;
            var ground = RestingHeight + RoadRide.Rise(beatsPassed, -scrap.Place.Z);
            if (scrap.Place.Y < ground && scrap.Velocity.Y < 0)
            {
                scrap.Place.Y = ground;
                scrap.Velocity *= new Vector3(Friction, -Bounce, Friction);
                scrap.Spin *= Friction;
            }
        }
    }

    public void Clear()
    {
        Array.Clear(_scraps);
        _beatsPassed = null;
    }

    private float Next(float from, float to) => from + (to - from) * _random.NextSingle();
}
