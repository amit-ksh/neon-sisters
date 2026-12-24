using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NeonSisters.Fx;
using Xunit;

namespace NeonSisters.Tests;

public class MeshSketchTests
{
    public static TheoryData<string> Shapes => ["ball", "cup", "cone", "tube", "box", "slab", "ribbon"];

    private static MeshSketch Make(string shape)
    {
        var sketch = new MeshSketch().At(1, 2, 3, 20, 30, 40);
        return shape switch
        {
            "ball" => sketch.Ball(0.5f, 1.2f),
            "cup" => sketch.Lathe(9, new(0.3f, 0), new(0.4f, 1), new(0.35f, 1), new(0.25f, 0.1f)),
            "cone" => sketch.Lathe(8, new(0.5f, 0), new(0, 1)),
            "tube" => sketch.Tube(7, new(0, 0, 0, 0.1f), new(0, 1, 0, 0.12f), new(1, 1, 0, 0.1f), new(1, 1, 1, 0.05f)),
            "ribbon" => sketch.Ribbon(Vector3.UnitX, new(0, 0, 0, 0.2f), new(0, 1, 0, 0.15f), new(0, 1.5f, 0.5f, 0.1f)),
            "box" => sketch.Box(1, 2, 0.5f, 0.05f),
            _ => sketch.Box(1, 0.02f, 1, 0.5f)
        };
    }

    private static IEnumerable<(Vector3 A, Vector3 B, Vector3 C)> Triangles(MeshSketch sketch)
    {
        for (var index = 0; index < sketch.Indices.Count; index += 3)
        {
            yield return (sketch.Positions[sketch.Indices[index]], sketch.Positions[sketch.Indices[index + 1]], sketch.Positions[sketch.Indices[index + 2]]);
        }
    }

    private static (int, int, int) Key(Vector3 place) =>
        ((int)MathF.Round(place.X * 1000), (int)MathF.Round(place.Y * 1000), (int)MathF.Round(place.Z * 1000));

    /// <summary>Every edge is used once in each direction: nothing is open, doubled or inside out.</summary>
    [Theory]
    [MemberData(nameof(Shapes))]
    public void ShapesAreClosedAndFaceOutwards(string shape)
    {
        var sketch = Make(shape);
        var edges = new Dictionary<((int, int, int), (int, int, int)), int>();
        var volume = 0f;
        foreach (var (a, b, c) in Triangles(sketch))
        {
            foreach (var edge in new[] { (Key(a), Key(b)), (Key(b), Key(c)), (Key(c), Key(a)) })
            {
                edges[edge] = edges.GetValueOrDefault(edge) + 1;
            }

            volume += Vector3.Dot(a, Vector3.Cross(b, c)) / 6;
        }

        Assert.All(edges, edge => Assert.Equal((1, 1), (edge.Value, edges.GetValueOrDefault((edge.Key.Item2, edge.Key.Item1)))));
        // Clockwise from outside makes the volume negative.
        Assert.True(volume < 0, $"volume {volume}");
    }

    [Theory]
    [MemberData(nameof(Shapes))]
    public void NormalsHaveLengthOneAndAgreeWithTheirFaces(string shape)
    {
        var sketch = Make(shape);
        Assert.Equal(sketch.Positions.Count, sketch.Normals.Count);
        Assert.Equal(sketch.Positions.Count, sketch.Colors.Count);
        Assert.All(sketch.Normals, normal => Assert.Equal(1, normal.Length(), 3));
        Assert.All(sketch.SmoothNormals(), normal => Assert.Equal(1, normal.Length(), 3));
        for (var index = 0; index < sketch.Indices.Count; index += 3)
        {
            var corners = sketch.Indices.Skip(index).Take(3).ToArray();
            var outside = Vector3.Normalize(Vector3.Cross(sketch.Positions[corners[2]] - sketch.Positions[corners[0]], sketch.Positions[corners[1]] - sketch.Positions[corners[0]]));
            Assert.All(corners, corner => Assert.True(Vector3.Dot(outside, sketch.Normals[corner]) > 0.55f, $"corner {corner}"));
        }
    }

    [Fact]
    public void OnABallAllFacesOfAPlaceShareOneNormal()
    {
        var ball = new MeshSketch().Ball(1, 2, 16, 12);
        var places = ball.Positions.Select((place, index) => (Key: Key(place), Way: ball.Normals[index], IsTip: MathF.Abs(place.Y) > 0.999f)).Where(corner => !corner.IsTip);
        Assert.All(places.GroupBy(corner => corner.Key), place => Assert.All(place, corner => Assert.Equal(1, Vector3.Dot(corner.Way, place.First().Way), 4)));
    }

    [Fact]
    public void AnEdgeOfSixtyDegreesStaysHard()
    {
        var hat = new MeshSketch().Lathe(12, new(1, 0), new(1, 1), new(0.134f, 1.5f));
        Assert.All(hat.Normals, normal => Assert.True(MathF.Abs(normal.Y) is < 0.001f or > 0.86f, $"{normal}"));
    }

    [Fact]
    public void HowAFaceIsCutIntoTrianglesDoesNotBendTheInkLine()
    {
        var sketch = new MeshSketch().Box(2, 2, 2, 0.3f);
        Assert.All(sketch.SmoothNormals(), normal =>
        {
            var sizes = new[] { MathF.Abs(normal.X), MathF.Abs(normal.Y), MathF.Abs(normal.Z) }.Order().ToArray();
            Assert.Equal(sizes[0], sizes[1], 3);
            Assert.True(sizes[2] > sizes[1] + 0.1f);
        });
    }

    [Fact]
    public void CornersOneCentimetreApartAreDifferentPlaces()
    {
        var sketch = new MeshSketch().Box(0.1f, 0.1f, 0.1f, 0.01f);
        Assert.Equal(24, sketch.SmoothNormals().Select(Key).Distinct().Count());
    }

    [Fact]
    public void PathsWithRepeatedPointsOrATurnStraightBackStayWhole()
    {
        var repeated = new MeshSketch().Tube(6, new(0, 0, 0, 0.1f), new(0, 0, 0, 0.1f), new(0, 1, 0, 0.1f), new(0, 1, 0, 0.1f));
        var back = new MeshSketch().Tube(6, new(0, 0, 0, 0.1f), new(0, 1, 0, 0.1f), new(0, 0.2f, 0, 0.1f));
        var band = new MeshSketch().Ribbon(Vector3.UnitX, new(0, 0, 0, 0.1f), new(0, 0, 0, 0.1f), new(0, 1, 0, 0.1f), new(0, 0.5f, 0, 0.1f));
        Assert.All([repeated, back, band], sketch =>
        {
            Assert.All(sketch.Positions, place => Assert.True(float.IsFinite(place.Length())));
            Assert.All(sketch.SmoothNormals(), normal => Assert.Equal(1, normal.Length(), 3));
        });
    }

    [Fact]
    public void AMistakeInAPathIsReportedAtOnce()
    {
        Assert.Throws<ArgumentException>(() => new MeshSketch().Ribbon(Vector3.UnitY, new(0, 0, 0, 0.1f), new(0, 1, 0, 0.1f)));
        Assert.Throws<ArgumentException>(() => new MeshSketch().Tube(6, new(0, 0, 0, 0.1f), new(0, 0, 0, 0.2f)));
    }

    /// <summary>The ink line pushes corners along these: at one place there must be one direction.</summary>
    [Theory]
    [MemberData(nameof(Shapes))]
    public void SmoothNormalsKeepTheInkLineClosed(string shape)
    {
        var sketch = Make(shape).Wobble(0.01f);
        var smooth = sketch.SmoothNormals();
        var places = sketch.Positions.Select((place, index) => (Key: Key(place), Way: smooth[index])).GroupBy(corner => corner.Key);
        Assert.All(places, place => Assert.All(place, corner => Assert.Equal(1, Vector3.Dot(corner.Way, place.First().Way), 3)));
    }

    [Fact]
    public void ACornerOfABoxPointsAwayFromAllThreeSides()
    {
        var sketch = new MeshSketch().Box(2, 2, 2, 0.0001f);
        var smooth = sketch.SmoothNormals();
        for (var index = 0; index < smooth.Length; index++)
        {
            Assert.Equal(1, Vector3.Dot(smooth[index], Vector3.Normalize(sketch.Positions[index])), 2);
        }
    }

    [Fact]
    public void HardEdgesStayHardAndRoundOnesRound()
    {
        // The side of a can is upright right up to its rim.
        var can = new MeshSketch().Lathe(12, new(1, 0), new(1, 1));
        Assert.Contains(can.Normals, normal => MathF.Abs(normal.Y) < 0.001f);
        Assert.All(can.Normals, normal => Assert.True(MathF.Abs(normal.Y) is < 0.001f or > 0.999f));
        // On a ball neighbours share one normal.
        var ball = new MeshSketch().Ball(1, 2, 16, 12);
        for (var index = 0; index < ball.Positions.Count; index++)
        {
            Assert.True(Vector3.Dot(ball.Normals[index], Vector3.Normalize(ball.Positions[index])) > 0.96f);
        }
    }

    [Fact]
    public void PartsKeepTheirColourAndPlace()
    {
        var sketch = new MeshSketch().In("ff4f3e").Box(1, 1, 1).At(10, 0, 0).In("000000").Box(1, 1, 1);
        Assert.Equal(new Vector3(1, 79 / 255f, 62 / 255f), sketch.Colors[0]);
        Assert.Equal(Vector3.Zero, sketch.Colors[^1]);
        Assert.InRange(sketch.Positions[0].X, -0.51f, 0.51f);
        Assert.InRange(sketch.Positions[^1].X, 9.49f, 10.51f);
    }

    [Fact]
    public void WobbleIsTheSameEveryTime()
    {
        Assert.Equal(new MeshSketch().Ball(1, 1).Wobble(0.05f, 3).Positions, new MeshSketch().Ball(1, 1).Wobble(0.05f, 3).Positions);
        Assert.NotEqual(new MeshSketch().Ball(1, 1).Wobble(0.05f, 3).Positions, new MeshSketch().Ball(1, 1).Wobble(0.05f, 4).Positions);
    }

    [Fact]
    public void ARibbonIsSeenFromBothSides()
    {
        var ribbon = new MeshSketch().Ribbon(Vector3.UnitX, new(0, 0, 0, 0.2f), new(0, 1, 0, 0.1f));
        Assert.Contains(ribbon.Normals, normal => normal.Z > 0.99f);
        Assert.Contains(ribbon.Normals, normal => normal.Z < -0.99f);
        // Six sides, so that it has an ink line too.
        Assert.Equal(12, ribbon.Indices.Count / 3);
    }
}
