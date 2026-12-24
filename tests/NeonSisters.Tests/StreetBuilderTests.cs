using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NeonSisters.Fx;
using NeonSisters.Gameplay;
using Xunit;

namespace NeonSisters.Tests;

public class StreetBuilderTests
{
    /// <summary>The loneliest machine is as broad as this on each side of its lane.</summary>
    private const float Room = 0.9f;

    /// <summary>To the left and right of the middle when the sisters ride.</summary>
    private const float RideRoom = 4f;
    private const string Alarm = "ff4f3e";

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void NothingStandsWhereMachinesRun(int beat)
    {
        foreach (var (piece, sketch) in StreetBuilder.Build(beat).Sketches)
        {
            foreach (var place in PlacesOn(sketch))
            {
                AssertFree(piece, place);
            }
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void AlarmRedBelongsToDangerOnly(int beat)
    {
        foreach (var sketch in StreetBuilder.Build(beat).Sketches.Values)
        {
            foreach (var paint in sketch.Colors)
            {
                Assert.True(ColourDistance.Between(paint, Alarm) >= 15, $"{paint} looks like danger");
            }
        }

        Assert.All(StreetBuilder.Build(beat).Lamps, lamp => Assert.True(ColourDistance.Between(lamp.Hex, Alarm) >= 15, $"{lamp.Hex} looks like danger"));
    }

    /// <summary>The sisters ride along the middle of the whole road, not only of the part that machines come from.</summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public void NothingStandsWhereTheSistersRide(int beat)
    {
        var start = RoadRide.Metres(beat - 1);
        foreach (var (piece, sketch) in StreetBuilder.Build(beat).Sketches)
        {
            foreach (var place in PlacesOn(sketch))
            {
                var height = place.Y - RoadRide.HeightAt(start - place.Z);
                var isInTheWay = Math.Abs(place.X) < RideRoom && -place.Z is > 0 and < RoadRide.MetresPerBeat && height is > 0.2f and < 3.4f;
                Assert.False(isInTheWay, $"{piece} stands in the way at {place}");
            }
        }
    }

    /// <summary>From the first stone to the bell tower: no step, no hole, and the ramp goes up.</summary>
    [Fact]
    public void TheRoadHasNoStepAndNoHole()
    {
        MeshSketch[] grounds = [.. Enumerable.Range(1, 3).Select(beat => StreetBuilder.Build(beat).Sketches[StreetPiece.Ground])];
        for (var metres = 0f; metres < RoadRide.Metres(2) + 28; metres += 0.5f)
        {
            var top = float.NegativeInfinity;
            for (var beat = 0; beat < grounds.Length; beat++)
            {
                var place = new Vector2(1.37f, RoadRide.Metres(beat) - metres);
                top = MathF.Max(top, TopAt(grounds[beat], place) + RoadRide.Climb(beat));
            }

            Assert.InRange(top - RoadRide.HeightAt(metres), -0.12f, 0.12f);
        }
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void HasAFewLampsAndIsTheSameEveryTime(int beat)
    {
        var site = StreetBuilder.Build(beat);
        var again = StreetBuilder.Build(beat);
        Assert.InRange(site.Lamps.Count, 1, 6);
        Assert.Equal(site.Lamps, again.Lamps);
        foreach (var (piece, sketch) in site.Sketches)
        {
            Assert.Equal(sketch.Positions, again.Sketches[piece].Positions);
        }
    }

    [Fact]
    public void ThereAreThreeBeats() => Assert.Throws<ArgumentOutOfRangeException>(() => StreetBuilder.Build(4));

    [Fact]
    public void TheFarCityStaysFarAway()
    {
        foreach (var sketch in StreetBuilder.FarCity().Sketches.Values)
        {
            Assert.All(sketch.Positions, place => Assert.True(place.Z < -80));
        }
    }

    /// <summary>Points all over the triangles: a long wall has no corner in the street.</summary>
    private static IEnumerable<Vector3> PlacesOn(MeshSketch sketch)
    {
        for (var index = 0; index < sketch.Indices.Count; index += 3)
        {
            var a = sketch.Positions[sketch.Indices[index]];
            var b = sketch.Positions[sketch.Indices[index + 1]];
            var c = sketch.Positions[sketch.Indices[index + 2]];
            for (var one = 0; one <= 12; one++)
            {
                for (var two = 0; two <= 12 - one; two++)
                {
                    yield return (a * one + b * two + c * (12 - one - two)) / 12;
                }
            }
        }
    }

    /// <summary>Height of the highest triangle over a place (x, z).</summary>
    private static float TopAt(MeshSketch sketch, Vector2 place)
    {
        var top = float.NegativeInfinity;
        for (var index = 0; index < sketch.Indices.Count; index += 3)
        {
            var a = sketch.Positions[sketch.Indices[index]];
            var b = sketch.Positions[sketch.Indices[index + 1]] - a;
            var c = sketch.Positions[sketch.Indices[index + 2]] - a;
            var area = b.X * c.Z - c.X * b.Z;
            var (x, z) = (place.X - a.X, place.Y - a.Z);
            var one = (x * c.Z - c.X * z) / area;
            var two = (b.X * z - x * b.Z) / area;
            if (MathF.Abs(area) > 1e-6f && one >= 0 && two >= 0 && one + two <= 1)
            {
                top = MathF.Max(top, a.Y + one * b.Y + two * c.Y);
            }
        }

        return top;
    }

    private static void AssertFree(StreetPiece piece, Vector3 place)
    {
        var distance = -place.Z;
        if (distance is < 0 or > Lanes.FarDistance || place.Y is < 0.15f or > 3f)
        {
            return;
        }

        var isBeside = place.X < Lanes.X(1, distance) - Room || place.X > Lanes.X(Lanes.Count, distance) + Room;
        Assert.True(isBeside, $"{piece} stands in the way at {place}");
    }
}
