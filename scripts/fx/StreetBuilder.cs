using System;
using System.Numerics;
using NeonSisters.Gameplay;
using static NeonSisters.Fx.StreetPiece;

namespace NeonSisters.Fx;

/// <summary>
/// Builds the three beats of Night Road from simple shapes (docs/ART_STYLE.md section 5). The player stands at the origin
/// of the beat and looks along −z. The road between the lanes stays free.
/// </summary>
public static class StreetBuilder
{
    private const string Brick = "6b4234";
    private const string DarkBrick = "4f3230";
    private const string Plum = "4a3448";
    private const string Slate = "3b4a52";
    private const string Plaster = "8a7a62";
    private const string Wood = "5c4334";
    private const string Iron = "3a3942";
    private const string Stone = "5a5f60";
    private const string Cloth = "cdbf9a";
    private const string Copper = "7f5a3a";
    private const string Verdigris = "4f7a6c";
    private const string Sodium = "ff9a3c";
    private const string Bronze = "f0a038";
    private const string Mint = "8fe3c7";
    private const string Lime = "b7f03a";
    private const string White = "ffffff";

    public static StreetSite Build(int beat) => beat switch
    {
        1 => CanalRow(),
        2 => FoundryYard(),
        3 => BellGate(),
        _ => throw new ArgumentOutOfRangeException(nameof(beat))
    };

    /// <summary>Roofs and chimneys on the horizon. They do not come nearer.</summary>
    public static StreetSite FarCity()
    {
        var site = new StreetSite(77);
        for (var row = 0; row < 2; row++)
        {
            var depth = row == 0 ? -112f : -92f;
            for (var x = -92f; x < 92f; x += site.Between(5, 9))
            {
                var width = site.Between(6, 12);
                var height = site.Between(7, 13) + row * -2f;
                site.Put(Ground, Slate, x, height / 2, depth).Box(width, height, 4, 0.1f);
                if (site.Chance(0.55f))
                {
                    site.Put(Ground, Slate, x, height, depth, 0, 0, 45).Box(width * 0.62f, width * 0.62f, 3.6f, 0.1f);
                }

                if (site.Chance(0.4f))
                {
                    var stack = site.Between(16, 30);
                    site.Put(Ground, Slate, x + width * 0.3f, 0, depth - 2).Lathe(8, new Vector2(1.5f, 0), new Vector2(0.95f, stack), new Vector2(1.2f, stack), new Vector2(1.2f, stack + 0.8f));
                }
            }
        }

        site.Put(Moon, White, 27, 33, -128, 90).Lathe(28, new(5.6f, 0), new(5.6f, 0.2f));
        return site;
    }

    private static StreetSite CanalRow()
    {
        var site = new StreetSite(11);
        Land(site, 46);
        Cobbles(site, -10, 9.6f, 8, -46);
        // The canal and its walls.
        site.Put(StreetPiece.Bronze, White, 13.2f, -0.12f, -19).Box(7.0f, 0.1f, 54);
        site.Put(Building, Stone, 9.6f, -0.45f, -19).Box(0.7f, 1.0f, 54, 0.08f);
        site.Put(Building, Stone, 16.8f, -0.1f, -19).Box(0.7f, 1.2f, 54, 0.08f);
        for (var z = 2f; z > -44; z -= 4.6f)
        {
            Bollard(site, 9.5f, z);
        }

        // Houses lean in from the left, others stand with their feet at the canal.
        float[] left = [6.4f, 5.6f, 7.0f, 5.8f, 6.6f, 6.2f, 6.4f];
        var at = 5f;
        foreach (var width in left)
        {
            site.MoveTo(-9.4f, 0, at - width / 2, 0);
            House(site, width, site.Between(6.6f, 9.4f), site.OneOf(Brick, DarkBrick, Plum, Plaster), site.Between(-2.2f, 0.4f));
            at -= width + 0.15f;
        }

        at = 1f;
        foreach (var width in left)
        {
            site.MoveTo(17.2f, 0.1f, at - width / 2, 180);
            House(site, width, site.Between(6.2f, 10.2f), site.OneOf(DarkBrick, Brick, Slate, Plum), site.Between(-1.4f, 0.4f));
            at -= width + 0.1f;
        }

        site.MoveTo(0, 0, 0);
        LampPost(site, -7.7f, -10.5f, 1);
        LampPost(site, -7.9f, -25, 1, isSpare: true);
        LampPost(site, 9.0f, -18, -1);
        site.Light(14.5f, 1.4f, -13, Bronze, 2.6f, 9);
        site.Light(14.5f, 1.4f, -25, Bronze, 2.6f, 9);
        Barrel(site, -8.2f, -14.2f, Copper);
        Barrel(site, -8.7f, -13.2f, Verdigris);
        Crate(site, -8.3f, -18.4f, 1.0f, 12);
        Crate(site, -8.5f, -19.6f, 0.8f, -9);
        Crate(site, -8.4f, -18.9f, 0.7f, 30, 1.0f);
        Crate(site, 9.0f, -26.5f, 0.9f, 20);
        Barrel(site, 8.9f, -28, Copper);
        WashingLine(site, new Vector3(-9.2f, 6.4f, -19), new Vector3(17.0f, 7.2f, -22));
        WashingLine(site, new Vector3(-9.2f, 5.6f, -30), new Vector3(17.0f, 6.2f, -28.5f));
        FishSign(site, -8.7f, 4.2f, -16.4f);
        ArrowSign(site, 16.1f, 3.7f, -23.5f);
        CraneBridge(site, -36);
        return site;
    }

    private static StreetSite FoundryYard()
    {
        var site = new StreetSite(22);
        Land(site, 46);
        Cobbles(site, -15, 15, 3, -34);
        Vat(site, -13.0f, -20, 3.4f, 4.4f);
        Vat(site, -14.5f, -30, 3.8f, 5.6f);
        Vat(site, 14.6f, -25.5f, 3.4f, 5.0f);
        // Bronze runs from vat to vat in a gutter.
        site.Put(Prop, Iron, -13.8f, 5.0f, -25, 6).Box(1.0f, 0.3f, 4.6f, 0.05f);
        site.Put(StreetPiece.Bronze, White, -13.8f, 5.2f, -25, 6).Box(0.7f, 0.08f, 4.6f);
        // The furnace hall on the right.
        site.Put(Building, DarkBrick, 14.2f, 4.2f, -9.5f).Box(5, 8.4f, 15, 0.12f);
        for (var bay = 0; bay < 3; bay++)
        {
            var z = -4.4f - bay * 5;
            site.Put(Building, Plum, 14.2f, 9.1f, z, 0, 0, 0).Box(5.4f, 1.6f, 4.4f, 0.1f);
            site.Put(Building, Slate, 14.2f, 10.2f, z, -24).Box(5.6f, 0.3f, 4.8f, 0.06f);
            FurnaceMouth(site, 11.7f, z);
        }

        // The wall of pipes on the left.
        site.Put(Building, Brick, -13.2f, 3.6f, -7.5f).Box(3, 7.2f, 15, 0.12f);
        PipeRun(site, -11.4f, -1, -14.6f, 1.3f, Copper);
        PipeRun(site, -11.3f, -1, -14.6f, 2.3f, Verdigris);
        PipeRun(site, -11.5f, -1, -14.6f, 4.6f, Copper);
        SightGlass(site, -11.05f, 2.9f, -8.4f);
        SightGlass(site, -11.05f, 2.9f, -11.6f);
        Chimney(site, -19, -34, 19, 1.5f);
        Chimney(site, 19.5f, -33, 23, 1.7f);
        Chimney(site, 10.5f, -41, 17, 1.3f);
        Ingots(site, -9.6f, -16.2f);
        Ingots(site, 10.0f, -20.4f);
        Barrel(site, -10.2f, -12.6f, Copper);
        Barrel(site, 10.4f, -17.2f, Verdigris);
        Barrel(site, 10.9f, -16.2f, Copper);
        Gantry(site, -31);
        // The way up to the Bell Gate, between two walls.
        const float rise = RoadRide.ClimbMetres;
        const float run = RoadRide.RampMetres;
        site.Put(Ground, Slate, 0, rise / 2 - 0.25f, run / 2 - RoadRide.MetresPerBeat, MathF.Atan2(rise, run) * 180 / MathF.PI)
            .Box(18, 0.5f, MathF.Sqrt(rise * rise + run * run) + 0.1f);
        site.Put(Building, Stone, -11.8f, 1.7f, -39.5f).Box(6.5f, 3.6f, 9, 0.12f);
        site.Put(Building, Stone, 11.8f, 1.7f, -39.5f).Box(6.5f, 3.6f, 9, 0.12f);
        site.Light(-12, 6.4f, -20, Bronze, 2.6f, 10);
        site.Light(13, 6.6f, -25, Bronze, 2.4f, 10);
        site.Light(10.4f, 1.6f, -9.4f, Sodium, 2.0f, 6);
        site.Light(-10.6f, 2.9f, -10, Mint, 1.2f, 4.5f, isSpare: true);
        site.Light(-12.5f, 7, -29, Bronze, 2.2f, 10, isSpare: true);
        return site;
    }

    private static StreetSite BellGate()
    {
        var site = new StreetSite(33);
        // As far as the roofs on the horizon.
        Land(site, 116);
        Cobbles(site, -20, 20, 0, -40);
        // A ring of paler stones where the great bell used to hang above.
        for (var step = 0; step < 26; step++)
        {
            var (sine, cosine) = MathF.SinCos(MathF.Tau * step / 26);
            site.Put(Prop, Stone, cosine * 6.2f + 0.6f, 0.03f, sine * 6.2f - 15, 0, -step * 360f / 26).Box(0.7f, 0.1f, 1.1f, 0.03f);
        }

        BellTower(site, 0.6f, -31);
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            // Walls of the old guild on both sides, with buttresses and blind arches.
            var x = side * 14.5f;
            site.Put(Building, DarkBrick, x, 3.4f, -15).Box(3, 6.8f, 32, 0.12f);
            site.Put(Building, Stone, x - side * 0.1f, 7.0f, -15).Box(3.6f, 0.5f, 32.4f, 0.08f);
            for (var z = -3f; z > -30; z -= 5.6f)
            {
                site.Put(Building, Stone, x - side * 1.7f, 2.6f, z).Box(1.0f, 5.2f, 1.1f, 0.1f);
                site.Put(Building, Stone, x - side * 1.55f, 5.4f, z, 0, 0, side * 24).Box(1.3f, 0.3f, 1.3f, 0.06f);
                site.Put(Building, "232430", x - side * 1.47f, 2.0f, z - 2.8f).Box(0.2f, 3.2f, 2.4f, 0.05f);
            }

            LampPost(site, side * 9.6f, -11, -side, isLit: false);
            LampPost(site, side * 9.8f, -22, -side, isLit: false);
        }

        // What is left of a bell.
        site.Put(Prop, Copper, -8.8f, 0.55f, -17.5f, 104, 20).Lathe(14, new(1.15f, 0), new(1.0f, 0.25f), new(0.78f, 0.9f), new(0.62f, 1.3f), new(0.5f, 1.3f), new(0.7f, 0.85f), new(0.92f, 0.1f));
        site.Put(Prop, Copper, 9.4f, 0.25f, -17.0f, 20, 70, 12).Box(1.4f, 0.16f, 1.0f, 0.04f);
        site.Put(Prop, Copper, 8.6f, 0.2f, -18.2f, -14, 20, 6).Box(0.9f, 0.14f, 1.2f, 0.04f);
        Crate(site, -10.4f, -8.4f, 1.1f, 16);
        Barrel(site, 10.6f, -7.6f, Verdigris);
        ArrowSign(site, 12.0f, 4.2f, -17.0f);
        site.Light(10.9f, 4.2f, -17, Lime, 1.0f, 5, isSpare: true);
        site.Light(0.6f, 2.6f, -26.5f, Sodium, 1.8f, 8);
        return site;
    }

    // ---- Parts -------------------------------------------------------------------------------------------------

    /// <summary>What lies beside and behind the houses: without it the sky would begin at their feet.</summary>
    private static void Land(StreetSite site, float length) => site.Put(Ground, Slate, 0, -3, 1 - length / 2).Box(190, 4, length);

    /// <summary>A street with single stones that stand out, more of them at the edges.</summary>
    private static void Cobbles(StreetSite site, float left, float right, float near, float far)
    {
        site.Put(Ground, Slate, (left + right) / 2, -0.5f, (near + far) / 2).Box(right - left, 1, near - far, 0.02f);
        for (var stone = 0; stone < 90; stone++)
        {
            var x = site.Between(left + 0.6f, right - 0.6f);
            var z = site.Between(-4, far + 2);
            site.Put(Ground, site.OneOf(Slate, Stone, "2f3b43"), x, 0.0f, z, 0, site.Between(-14, 14)).Box(site.Between(0.5f, 1.1f), 0.07f, site.Between(0.35f, 0.7f), 0.03f);
        }
    }

    /// <summary>A house whose front looks along +x and stands at x = 0.</summary>
    private static void House(StreetSite site, float width, float height, string wall, float lean)
    {
        const float depth = 4.5f;
        var storeys = height > 8 ? 3 : 2;
        var storey = (height - 0.6f) / storeys;
        for (var floor = 0; floor < storeys; floor++)
        {
            // Every storey stands a little further out than the one below.
            var front = floor * 0.28f;
            var y = floor * storey;
            site.Put(Building, wall, front - depth / 2, y + storey / 2, 0, 0, 0, lean).Box(depth, storey, width, 0.08f);
            site.Put(Building, Wood, front + 0.02f, y + storey - 0.06f, 0, 0, 0, lean).Box(0.4f, 0.24f, width + 0.1f, 0.04f);
            var windows = width > 6.2f ? 3 : 2;
            for (var window = 0; window < windows; window++)
            {
                var z = width * ((window + 0.5f) / windows - 0.5f);
                if (floor == 0 && window == 0)
                {
                    Door(site, front, z);
                    continue;
                }

                Window(site, front, y + storey * 0.52f, z, site.Chance(floor == 0 ? 0.6f : 0.42f));
            }
        }

        // The roof leans over the front.
        var top = storeys * storey;
        var over = (storeys - 1) * 0.28f;
        site.Put(Building, Slate, over - depth * 0.24f, top + 0.62f, 0, 0, 0, -31).Box(depth * 0.72f, 0.26f, width + 0.5f, 0.05f);
        site.Put(Building, wall, over - depth * 0.45f, top + 0.5f, 0).Box(depth * 0.8f, 1.1f, width - 0.1f, 0.05f);
        if (site.Chance(0.75f))
        {
            var z = site.Between(-width * 0.3f, width * 0.3f);
            site.Put(Building, DarkBrick, over - depth * 0.4f, top + 1.9f, z).Box(0.8f, 2.4f, 0.9f, 0.05f);
            site.Put(Building, Stone, over - depth * 0.4f, top + 3.1f, z).Box(1.0f, 0.2f, 1.1f, 0.04f);
        }

        if (site.Chance(0.6f))
        {
            // A drainpipe that has seen better days.
            var z = width * 0.47f;
            site.Put(Prop, site.OneOf(Copper, Verdigris), 0, 0, 0)
                .Tube(6, new(0.16f, 0.2f, z, 0.07f), new(0.18f, height * 0.4f, z + 0.03f, 0.07f), new(0.36f, height * 0.55f, z, 0.07f), new(over + 0.2f, top, z, 0.07f));
        }

    }

    private static void Door(StreetSite site, float x, float z)
    {
        site.Put(Building, Wood, x + 0.02f, 1.2f, z).Box(0.22f, 2.4f, 1.3f, 0.04f);
        site.Put(Building, site.OneOf("2f4a50", "5a3440", "3f4a3a"), x + 0.08f, 1.1f, z).Box(0.2f, 2.1f, 1.0f, 0.04f);
        site.Put(Building, Stone, x + 0.3f, 0.1f, z).Box(0.8f, 0.2f, 1.6f, 0.05f);
    }

    private static void Window(StreetSite site, float x, float y, float z, bool isLit)
    {
        site.Put(Building, Wood, x + 0.02f, y, z).Box(0.2f, 1.5f, 1.15f, 0.04f);
        site.Put(isLit ? StreetPiece.Window : Building, isLit ? White : "1c2733", x + 0.07f, y, z).Box(0.16f, 1.2f, 0.86f, 0.02f);
        site.Put(Building, Wood, x + 0.12f, y, z).Box(0.12f, 1.22f, 0.07f, 0.01f);
        site.Put(Building, Wood, x + 0.12f, y + 0.12f, z).Box(0.12f, 0.07f, 0.88f, 0.01f);
        site.Put(Building, Stone, x + 0.12f, y - 0.8f, z).Box(0.36f, 0.12f, 1.35f, 0.03f);
        if (site.Chance(0.5f))
        {
            var shutter = site.OneOf("2f4a50", "5a3440", "3f4a3a");
            site.Put(Building, shutter, x + 0.16f, y, z - 0.86f, 0, site.Between(4, 24)).Box(0.08f, 1.4f, 0.56f, 0.02f);
            site.Put(Building, shutter, x + 0.16f, y, z + 0.86f, 0, -site.Between(4, 24), site.Between(-3, 3)).Box(0.08f, 1.4f, 0.56f, 0.02f);
        }
    }

    /// <param name="site">Where.</param>
    /// <param name="x">Metres to the right.</param>
    /// <param name="z">Metres behind the player.</param>
    /// <param name="side">1 when the arm reaches to the right, −1 to the left.</param>
    /// <param name="isLit">A dark lamp stays dark.</param>
    /// <param name="isSpare">Its light is left out in the low tier.</param>
    private static void LampPost(StreetSite site, float x, float z, float side, bool isLit = true, bool isSpare = false)
    {
        site.Put(Prop, Iron, x, 0, z).Lathe(8, new(0.24f, 0), new(0.2f, 0.35f), new(0.1f, 0.45f), new(0.07f, 3.6f));
        site.Put(Prop, Iron, x, 0, z).Tube(6, new(0, 3.5f, 0, 0.06f), new(side * 0.05f, 4.1f, 0, 0.06f), new(side * 0.4f, 4.45f, 0, 0.05f), new(side * 0.8f, 4.3f, 0, 0.05f));
        site.Put(Prop, Iron, x + side * 0.8f, 3.95f, z).Lathe(8, new(0.34f, 0), new(0.1f, 0.3f), new(0.04f, 0.42f));
        site.Put(isLit ? StreetPiece.Window : Prop, isLit ? White : "2a2f38", x + side * 0.8f, 3.8f, z).Ball(0.2f, 0.4f, 10, 6);
        if (isLit)
        {
            site.Light(x + side * 0.9f, 3.5f, z, Sodium, 2.4f, 8, isSpare);
        }
    }

    private static void Bollard(StreetSite site, float x, float z) =>
        site.Put(Prop, Iron, x, 0.18f, z).Lathe(8, new(0.2f, 0), new(0.16f, 0.5f), new(0.24f, 0.58f), new(0.2f, 0.74f), new(0, 0.78f));

    private static void Barrel(StreetSite site, float x, float z, string hex)
    {
        site.Put(Prop, hex, x, 0, z).Lathe(12, new(0.38f, 0), new(0.46f, 0.35f), new(0.46f, 0.75f), new(0.38f, 1.1f), new(0.33f, 1.1f), new(0.33f, 1.04f));
        site.Put(Prop, Iron, x, 0.28f, z).Lathe(12, new(0.45f, 0), new(0.475f, 0.04f), new(0.475f, 0.09f), new(0.45f, 0.1f));
        site.Put(Prop, Iron, x, 0.74f, z).Lathe(12, new(0.45f, 0), new(0.475f, 0.01f), new(0.475f, 0.06f), new(0.44f, 0.1f));
    }

    private static void Crate(StreetSite site, float x, float z, float size, float turn, float y = 0)
    {
        site.Put(Prop, "7a5f42", x, y + size / 2, z, 0, turn).Box(size, size, size, 0.04f);
        site.Put(Prop, Wood, x, y + size * 0.93f, z, 0, turn).Box(size * 1.07f, size * 0.14f, size * 1.07f, 0.03f);
        site.Put(Prop, Wood, x, y + size * 0.07f, z, 0, turn).Box(size * 1.07f, size * 0.14f, size * 1.07f, 0.03f);
        site.Put(Prop, Wood, x, y + size / 2, z, 0, turn, 42).Box(size * 1.15f, size * 0.12f, size * 1.03f, 0.02f);
    }

    /// <summary>Shirts, a sheet and a single sock over the street.</summary>
    private static void WashingLine(StreetSite site, Vector3 from, Vector3 to)
    {
        const int pieces = 9;
        Vector3 On(float way) => Vector3.Lerp(from, to, way) - Vector3.UnitY * (3.2f * way * (1 - way));
        var rope = new Vector4[pieces + 1];
        for (var knot = 0; knot <= pieces; knot++)
        {
            rope[knot] = new Vector4(On(knot / (float)pieces), 0.025f);
        }

        site.Put(Prop, Iron, 0, 0, 0).Tube(4, rope);
        for (var piece = 1; piece < pieces; piece++)
        {
            if (site.Chance(0.3f))
            {
                continue;
            }

            var top = On((piece + site.Between(-0.2f, 0.2f)) / pieces);
            var length = site.Between(0.6f, 1.3f);
            var breadth = site.Between(0.5f, 1.2f);
            var blow = site.Between(0.05f, 0.35f);
            site.Put(Prop, site.OneOf(Cloth, "9fae9f", "b08a5a", "8d8478"), 0, 0, 0).Ribbon(
                Vector3.UnitX, new Vector4(top, breadth), new Vector4(top + new Vector3(0.03f, -length * 0.5f, blow * 0.4f), breadth * 0.96f),
                new Vector4(top + new Vector3(0.06f, -length, blow), breadth * 1.04f));
        }
    }

    private static void FishSign(StreetSite site, float x, float y, float z)
    {
        site.Put(Prop, Iron, x - 0.35f, y + 1.0f, z).Box(1.6f, 0.08f, 0.08f, 0.02f);
        site.Put(Prop, "1f2a33", x, y, z).Box(1.9f, 1.3f, 0.14f, 0.05f);
        site.Put(StreetPiece.Mint, White, x, y, z + 0.13f).Tube(
            6, new(-0.7f, 0.3f, 0, 0.045f), new(-0.45f, 0, 0, 0.045f), new(-0.1f, 0.3f, 0, 0.045f), new(0.35f, 0.3f, 0, 0.045f), new(0.72f, 0, 0, 0.045f),
            new(0.35f, -0.3f, 0, 0.045f), new(-0.1f, -0.3f, 0, 0.045f), new(-0.45f, 0, 0, 0.045f), new(-0.7f, -0.3f, 0, 0.045f), new(-0.7f, 0.3f, 0, 0.045f));
        site.Put(StreetPiece.Mint, White, x + 0.38f, y + 0.06f, z + 0.13f).Ball(0.06f, 0.12f, 8, 5);
        site.Light(x + 0.2f, y, z + 1, Mint, 1.4f, 5);
    }

    private static void ArrowSign(StreetSite site, float x, float y, float z)
    {
        site.Put(Prop, "1f2a33", x, y, z).Box(0.14f, 1.2f, 2.0f, 0.05f);
        site.Put(StreetPiece.Lime, White, x - 0.13f, y, z).Tube(6, new(0, 0, -0.75f, 0.05f), new(0, 0, 0.6f, 0.05f));
        site.Put(StreetPiece.Lime, White, x - 0.13f, y, z).Tube(6, new(0, 0.36f, -0.36f, 0.05f), new(0, 0, -0.78f, 0.05f), new(0, -0.36f, -0.36f, 0.05f));
    }

    /// <summary>The bridge of the harbour crane: the end of Canal Row, and the way into the yard.</summary>
    private static void CraneBridge(StreetSite site, float z)
    {
        foreach (var x in (ReadOnlySpan<float>)[-9.0f, 17.6f])
        {
            foreach (var foot in (ReadOnlySpan<float>)[-1.1f, 1.1f])
            {
                site.Put(Building, Iron, x + foot, 4.4f, z, 0, 0, -foot * 2.4f).Box(0.4f, 8.8f, 0.5f, 0.05f);
            }

            for (var step = 0; step < 4; step++)
            {
                site.Put(Building, Iron, x, 1.4f + step * 2.1f, z, 0, 0, step % 2 == 0 ? 42 : -42).Box(2.7f, 0.2f, 0.3f, 0.03f);
            }
        }

        site.Put(Building, Iron, 4.2f, 9.0f, z).Box(33, 0.7f, 1.4f, 0.08f);
        site.Put(Building, Iron, 4.2f, 10.7f, z).Box(31, 0.35f, 1.0f, 0.06f);
        for (var bay = 0; bay < 12; bay++)
        {
            site.Put(Building, Iron, -9.6f + bay * 2.45f, 9.9f, z, 0, 0, bay % 2 == 0 ? 38 : -38).Box(2.3f, 0.2f, 0.4f, 0.03f);
        }

        // The cabin with a light in it, and the hook.
        site.Put(Building, Brick, 5.6f, 7.9f, z + 0.3f).Box(2.4f, 1.8f, 2.0f, 0.08f);
        site.Put(StreetPiece.Window, White, 5.6f, 7.9f, z + 1.3f).Box(1.5f, 0.8f, 0.12f, 0.02f);
        site.Put(Prop, Iron, -3.4f, 0, z + 0.4f).Tube(
            6, new(0, 8.8f, 0, 0.05f), new(0, 6.6f, 0, 0.05f), new(0, 6.4f, 0, 0.16f), new(0.3f, 6.0f, 0, 0.14f), new(0.2f, 5.55f, 0, 0.13f), new(-0.2f, 5.5f, 0, 0.11f), new(-0.42f, 5.8f, 0, 0.05f));
    }

    private static void Vat(StreetSite site, float x, float z, float radius, float height)
    {
        site.Put(Building, Iron, x, 0, z).Lathe(
            18, new(radius * 0.86f, 0), new(radius, height * 0.3f), new(radius, height), new(radius * 1.08f, height + 0.05f), new(radius * 1.08f, height + 0.4f),
            new(radius * 0.94f, height + 0.4f), new(radius * 0.92f, height - 0.1f));
        site.Put(Building, Copper, x, height * 0.45f, z).Lathe(18, new(radius, 0), new(radius * 1.04f, 0.06f), new(radius * 1.04f, 0.44f), new(radius, 0.5f));
        site.Put(StreetPiece.Bronze, White, x, height + 0.18f, z).Lathe(18, new(radius * 0.93f, 0), new(radius * 0.93f, 0.06f));
        // A run of bronze over the rim.
        site.Put(StreetPiece.Bronze, White, x + (x < 0 ? 1 : -1) * radius * 0.72f, height * 0.62f, z + radius * 0.76f, 0, x < 0 ? 42 : -42).Box(0.6f, height * 0.72f, 0.12f, 0.05f);
        site.Put(StreetPiece.Bronze, White, x + (x < 0 ? 1 : -1) * radius * 0.6f, height * 0.72f, z + radius * 0.88f, 0, x < 0 ? 34 : -34).Box(0.3f, height * 0.5f, 0.12f, 0.05f);
    }

    private static void FurnaceMouth(StreetSite site, float x, float z)
    {
        site.Put(Building, Stone, x, 1.6f, z).Box(0.5f, 3.2f, 3.0f, 0.1f);
        site.Put(StreetPiece.Bronze, White, x - 0.2f, 1.35f, z).Box(0.2f, 2.0f, 1.9f, 0.3f);
        for (var bar = -2; bar <= 2; bar++)
        {
            site.Put(Prop, Iron, x - 0.36f, 1.35f, z + bar * 0.42f).Box(0.1f, 2.1f, 0.1f, 0.02f);
        }

        site.Put(Building, Iron, x - 0.2f, 2.8f, z).Box(0.5f, 0.3f, 2.6f, 0.06f);
    }

    private static void PipeRun(StreetSite site, float x, float from, float to, float y, string hex)
    {
        site.Put(Prop, hex, 0, 0, 0).Tube(8, new(x, 0, from, 0.2f), new(x, y - 0.3f, from, 0.2f), new(x, y, from - 0.3f, 0.2f), new(x, y, to + 0.3f, 0.2f), new(x, y + 0.3f, to, 0.2f), new(x, 7.4f, to, 0.2f));
        for (var z = from - 2; z > to + 1; z -= 3.1f)
        {
            site.Put(Prop, Iron, x, y, z, 90).Lathe(8, new(0.2f, -0.12f), new(0.29f, -0.1f), new(0.29f, 0.1f), new(0.2f, 0.12f));
        }
    }

    private static void SightGlass(StreetSite site, float x, float y, float z)
    {
        site.Put(StreetPiece.Mint, White, x, y, z).Ball(0.3f, 1.3f, 10, 7);
        site.Put(Prop, Copper, x, y + 0.72f, z).Lathe(8, new(0.12f, -0.16f), new(0.26f, -0.1f), new(0.2f, 0.16f));
        site.Put(Prop, Copper, x, y - 0.72f, z).Lathe(8, new(0.2f, -0.16f), new(0.26f, 0.1f), new(0.12f, 0.16f));
    }

    private static void Chimney(StreetSite site, float x, float z, float height, float radius)
    {
        site.Put(Building, DarkBrick, x, 0, z).Lathe(
            12, new(radius * 1.3f, 0), new(radius * 1.2f, 2), new(radius, 2.2f), new(radius * 0.72f, height), new(radius * 0.95f, height + 0.2f), new(radius * 0.95f, height + 1.1f),
            new(radius * 0.6f, height + 1.1f));
        site.Put(Building, Stone, x, height * 0.6f, z).Lathe(12, new(radius * 0.8f, 0), new(radius * 0.92f, 0.05f), new(radius * 0.9f, 0.4f), new(radius * 0.78f, 0.45f));
    }

    private static void Ingots(StreetSite site, float x, float z)
    {
        for (var row = 0; row < 3; row++)
        {
            for (var bar = 0; bar < 3 - row; bar++)
            {
                site.Put(Prop, "75663f", x + (bar - (2 - row) / 2f) * 0.55f, 0.17f + row * 0.33f, z).Box(0.48f, 0.3f, 1.3f, 0.08f);
            }
        }
    }

    /// <summary>A crane rail across the yard, with a ladle on a chain.</summary>
    private static void Gantry(StreetSite site, float z)
    {
        foreach (var x in (ReadOnlySpan<float>)[-9.8f, 10.8f])
        {
            site.Put(Building, Iron, x, 4.6f, z).Box(0.7f, 9.2f, 0.8f, 0.06f);
            site.Put(Building, Iron, x + (x < 0 ? 0.9f : -0.9f), 8.2f, z, 0, 0, x < 0 ? -45 : 45).Box(2.8f, 0.3f, 0.5f, 0.04f);
        }

        site.Put(Building, Iron, 0.5f, 9.3f, z).Box(21.8f, 0.8f, 1.0f, 0.08f);
        site.Put(Prop, Iron, 4.6f, 0, z).Tube(6, new(0, 9, 0, 0.06f), new(0, 7.4f, 0, 0.06f));
        site.Put(Building, Copper, 4.6f, 5.9f, z).Lathe(12, new(0.55f, 0), new(0.95f, 0.35f), new(1.05f, 1.5f), new(0.92f, 1.5f), new(0.85f, 1.2f));
        site.Put(StreetPiece.Bronze, White, 4.6f, 7.1f, z).Lathe(12, new(0.88f, 0), new(0.88f, 0.1f));
        site.Put(StreetPiece.Bronze, White, 5.4f, 6.8f, z + 0.65f, 0, 40).Box(0.35f, 1.0f, 0.14f, 0.05f);
    }

    /// <summary>The tower whose bell was melted. Through its belfry one sees the sky.</summary>
    private static void BellTower(StreetSite site, float x, float z)
    {
        const float half = 4.4f;
        foreach (var side in (ReadOnlySpan<float>)[-1, 1])
        {
            site.Put(Building, Stone, x + side * (half - 0.9f), 7.5f, z).Box(2.4f, 15, 6, 0.14f);
            site.Put(Building, DarkBrick, x + side * (half + 5.2f), 3.8f, z + 0.6f).Box(8.6f, 7.6f, 3.4f, 0.14f);
            site.Put(Building, Stone, x + side * (half + 5.2f), 7.8f, z + 0.6f).Box(9.0f, 0.5f, 3.9f, 0.08f);
            site.Put(Building, Stone, x + side * (half - 0.7f), 18.4f, z).Box(1.3f, 5.6f, 5.4f, 0.1f);
            // Light in the porter's window: somebody still waits for the bells.
            site.Put(StreetPiece.Window, White, x + side * (half + 3.4f), 4.4f, z + 2.34f).Box(0.9f, 1.3f, 0.1f, 0.02f);
            site.Put(Building, Wood, x + side * (half + 3.4f), 4.4f, z + 2.42f).Box(0.09f, 1.3f, 0.1f, 0.01f);
        }

        // The gate: an arch over a dark way.
        site.Put(Building, "1b1d29", x, 3.2f, z - 1.6f).Box(5.4f, 6.4f, 0.4f, 0.05f);
        site.Put(Building, Stone, x, 11, z).Box(6.6f, 8, 5.8f, 0.12f);
        for (var stone = 0; stone < 9; stone++)
        {
            var angle = MathF.PI * (stone + 0.5f) / 9;
            site.Put(Prop, "6f7472", x - MathF.Cos(angle) * 2.85f, 4.6f + MathF.Sin(angle) * 2.3f, z + 2.95f, 0, 0, 90 - angle * 180 / MathF.PI).Box(0.86f, 0.9f, 0.5f, 0.06f);
        }

        // A clock without hands.
        site.Put(Prop, Cloth, x, 11.4f, z + 3.0f, 90).Lathe(20, new(1.7f, 0), new(1.7f, 0.12f));
        site.Put(Prop, Iron, x, 11.4f, z + 2.98f, 90).Lathe(20, new(1.95f, 0), new(1.95f, 0.1f));
        site.Put(Building, Stone, x, 15.4f, z).Box(9.6f, 0.7f, 6.8f, 0.1f);
        site.Put(Building, Stone, x, 21.4f, z).Box(9.2f, 0.7f, 6.4f, 0.1f);
        site.Put(Building, Slate, x, 21.6f, z, 0, 45).Lathe(4, new(6.0f, 0), new(3.4f, 2.2f), new(0.35f, 7.4f), new(0, 8.6f));
        // The empty yoke.
        site.Put(Prop, Wood, x, 20.2f, z + 1).Box(5.6f, 0.5f, 0.6f, 0.06f);
        site.Put(Prop, Iron, x, 0, z + 1).Tube(6, new(0, 20, 0, 0.09f), new(0.1f, 18.6f, 0, 0.09f), new(-0.05f, 17.6f, 0, 0.12f));
    }
}
