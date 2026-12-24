using System;
using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>The two colours of an effect as on the screen (sRGB, 0 to 1): the paint, and its hot middle. The line is always ink.</summary>
public readonly record struct EffectPaint(Vector3 Body, Vector3 Core)
{
    public static readonly EffectPaint Rivet = Of("ffb03a", "fff1cf");
    public static readonly EffectPaint Jam = Of("6a2c4e", "ffc071");
    public static readonly EffectPaint Lime = Of("b7f03a", "f3e6c8");
    public static readonly EffectPaint Brass = Of("c2913f", "ffe0a0");
    public static readonly EffectPaint Toll = Of("8a6428", "b98a3c");

    /// <summary>Brass so dark that a ring of any size is no flash.</summary>
    public static readonly EffectPaint DullBrass = Of("5c4420", "7a5a2a");
    public static readonly EffectPaint Smoke = Of("8d8478", "cdbf9a");
    public static readonly EffectPaint Soot = Of("241d2e", "3a3044");
    public static readonly EffectPaint Steel = Of("9fb4bd", "f3e6c8");
    public static readonly EffectPaint Alarm = Of("ff4f3e", "ff4f3e");
    public static readonly EffectPaint Slag = Of("ff9a2e", "ffe0a0");
    public static readonly EffectPaint Mint = Of("8fe3c7", "f3e6c8");
    public static readonly EffectPaint Cream = Of("f3e6c8", "fff1cf");

    /// <summary>The warm colours of the fireworks.</summary>
    public static readonly EffectPaint[] Rockets = [Of("ff9a3c", "fff1cf"), Of("e86a8a", "ffe0a0"), Of("8fe3c7", "fff1cf"), Of("ffd35c", "fff1cf")];

    public static EffectPaint Of(string body, string core) => new(Colour(body), Colour(core));

    public static Vector3 Colour(string hex)
    {
        var bytes = Convert.FromHexString(hex);
        return new Vector3(bytes[0], bytes[1], bytes[2]) / 255f;
    }
}
