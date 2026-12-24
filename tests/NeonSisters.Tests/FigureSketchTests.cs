using System;
using System.Linq;
using System.Numerics;
using System.Reflection;
using NeonSisters.Fx;
using Xunit;

namespace NeonSisters.Tests;

/// <summary>All parts of machines and sisters.</summary>
public class FigureSketchTests
{
    public static TheoryData<string> Parts
    {
        get
        {
            var data = new TheoryData<string>();
            foreach (var method in new[] { typeof(MachineSketches), typeof(SisterSketches) }.SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Static)))
            {
                if (method.GetParameters().Length == 0)
                {
                    data.Add($"{method.DeclaringType!.Name}.{method.Name}");
                }
            }

            return data;
        }
    }

    private static MeshSketch Make(string part)
    {
        var names = part.Split('.');
        var type = names[0] == nameof(MachineSketches) ? typeof(MachineSketches) : typeof(SisterSketches);
        return (MeshSketch)type.GetMethod(names[1])!.Invoke(null, null)!;
    }

    [Theory]
    [MemberData(nameof(Parts))]
    public void EveryPartIsSoundAndCheap(string part)
    {
        var sketch = Make(part).Wobble(0.006f);
        Assert.InRange(sketch.Indices.Count / 3, 12, 6500);
        Assert.All(sketch.Positions, place => Assert.True(place.Length() < 8, $"{place}"));
        Assert.All(sketch.Normals, normal => Assert.Equal(1, normal.Length(), 0.01));
        Assert.All(sketch.SmoothNormals(), normal => Assert.Equal(1, normal.Length(), 0.01));
        Assert.All(sketch.Colors, color => Assert.InRange(MathF.Max(color.X, MathF.Max(color.Y, color.Z)), 0.05f, 1));
    }

    /// <summary>Alarm red is danger and nothing else, so no body may be painted with something close to it.</summary>
    [Theory]
    [MemberData(nameof(Parts))]
    public void NoPartIsPaintedInAlarmRed(string part)
    {
        var alarm = new Vector3(0xff, 0x4f, 0x3e) / 255;
        Assert.All(Make(part).Colors.Distinct(), color => Assert.True(Vector3.Distance(color, alarm) > 0.3f, $"{color * 255}"));
    }

    [Fact]
    public void TheSistersDifferInHeightAndBreadth()
    {
        // The hats are the highest parts of both.
        var tansy = SisterBuild.Tansy.HipHeight + SisterBuild.Tansy.Neck.Y + 0.245f + SisterSketches.TansyColander().Positions.Max(place => place.Y);
        var oda = SisterBuild.Oda.HipHeight + SisterBuild.Oda.Neck.Y + SisterSketches.OdaHead().Positions.Max(place => place.Y);
        Assert.InRange(tansy, 1.4f, 1.6f);
        Assert.InRange(oda, 1.75f, 1.9f);
        var bell = SisterSketches.TansySkirt().Positions;
        // A bell: much wider at the hem than at the waist. A door: nearly straight.
        Assert.True(bell.Max(place => place.X) > 1.7f * bell.Where(place => place.Y > 0).Max(place => place.X));
        var door = SisterSketches.OdaSkirt().Positions;
        Assert.True(door.Max(place => place.X) < 1.6f * door.Where(place => place.Y > 0).Max(place => place.X));
    }
}
