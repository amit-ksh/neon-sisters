using System;
using System.Globalization;
using System.Numerics;
using Xunit;

namespace NeonSisters.Tests;

/// <summary>How different two colours look to people: CIEDE2000. Up to 1 nobody sees it, 20 is another colour.</summary>
public static class ColourDistance
{
    public static double Between(string hex, string other) => Between(LabOf(Rgb(hex)), LabOf(Rgb(other)));

    public static double Between(Vector3 rgb, string other) => Between(LabOf(rgb), LabOf(Rgb(other)));

    private static Vector3 Rgb(string hex)
    {
        var value = int.Parse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Vector3(value >> 16, value >> 8 & 255, value & 255) / 255f;
    }

    private static (double L, double A, double B) LabOf(Vector3 rgb)
    {
        double r = Linear(rgb.X), g = Linear(rgb.Y), b = Linear(rgb.Z);
        var x = Curve((0.4124 * r + 0.3576 * g + 0.1805 * b) / 0.95047);
        var y = Curve(0.2126 * r + 0.7152 * g + 0.0722 * b);
        var z = Curve((0.0193 * r + 0.1192 * g + 0.9505 * b) / 1.08883);
        return (116 * y - 16, 500 * (x - y), 200 * (y - z));
    }

    private static double Linear(double value) => value <= 0.04045 ? value / 12.92 : Math.Pow((value + 0.055) / 1.055, 2.4);

    private static double Curve(double value) => value > 0.008856 ? Math.Cbrt(value) : 7.787 * value + 16 / 116.0;

    /// <summary>After Sharma, Wu and Dalal, "The CIEDE2000 color-difference formula" (2005).</summary>
    public static double Between((double L, double A, double B) one, (double L, double A, double B) two)
    {
        var mean = (Math.Sqrt(one.A * one.A + one.B * one.B) + Math.Sqrt(two.A * two.A + two.B * two.B)) / 2;
        var grey = 0.5 * (1 - Grey(mean));
        double a1 = one.A * (1 + grey), a2 = two.A * (1 + grey);
        double c1 = Math.Sqrt(a1 * a1 + one.B * one.B), c2 = Math.Sqrt(a2 * a2 + two.B * two.B);
        double h1 = Hue(one.B, a1), h2 = Hue(two.B, a2);
        var isGrey = c1 * c2 == 0;
        var turn = isGrey ? 0 : h2 - h1;
        turn = turn > 180 ? turn - 360 : turn < -180 ? turn + 360 : turn;
        var hue = isGrey ? h1 + h2 : Math.Abs(h1 - h2) <= 180 ? (h1 + h2) / 2 : h1 + h2 < 360 ? (h1 + h2 + 360) / 2 : (h1 + h2 - 360) / 2;
        double lightness = (one.L + two.L) / 2, chroma = (c1 + c2) / 2;
        var t = 1 - 0.17 * Cosine(hue - 30) + 0.24 * Cosine(2 * hue) + 0.32 * Cosine(3 * hue + 6) - 0.20 * Cosine(4 * hue - 63);
        var away = (lightness - 50) * (lightness - 50);
        var dl = (two.L - one.L) / (1 + 0.015 * away / Math.Sqrt(20 + away));
        var dc = (c2 - c1) / (1 + 0.045 * chroma);
        var dh = 2 * Math.Sqrt(c1 * c2) * Math.Sin(turn / 2 * Math.PI / 180) / (1 + 0.015 * chroma * t);
        var rotation = -Math.Sin(60 * Math.Exp(-Math.Pow((hue - 275) / 25, 2)) * Math.PI / 180) * 2 * Grey(chroma);
        return Math.Sqrt(dl * dl + dc * dc + dh * dh + rotation * dc * dh);
    }

    private static double Grey(double chroma) => Math.Sqrt(Math.Pow(chroma, 7) / (Math.Pow(chroma, 7) + Math.Pow(25, 7)));

    private static double Hue(double b, double a) => a == 0 && b == 0 ? 0 : (Math.Atan2(b, a) * 180 / Math.PI + 360) % 360;

    private static double Cosine(double degrees) => Math.Cos(degrees * Math.PI / 180);
}

public class ColourDistanceTests
{
    /// <summary>Three pairs from the paper's test data.</summary>
    [Theory]
    [InlineData(50, 2.6772, -79.7751, 50, 0, -82.7485, 2.0425)]
    [InlineData(50, 2.5, 0, 73, 25, -18, 27.1492)]
    [InlineData(60.2574, -34.0099, 36.2677, 60.4626, -34.1751, 39.4387, 1.2644)]
    public void MatchesThePaper(double l1, double a1, double b1, double l2, double a2, double b2, double distance) =>
        Assert.Equal(distance, ColourDistance.Between((l1, a1, b1), (l2, a2, b2)), 4);
}
