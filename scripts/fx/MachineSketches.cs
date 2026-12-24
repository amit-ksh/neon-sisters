using System;
using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>
/// The parts of the Night Shift (docs/GDD.md section 7). The origin of a body is the centre that can be hit, the origin of
/// a limb is its joint. Everybody looks along +z, at the player.
/// </summary>
public static class MachineSketches
{
    public const string Tin = "a59c8f";
    public const string Iron = "4b4550";
    public const string Rust = "7a4a35";
    public const string Brass = "c2913f";
    private const string DarkIron = "34323c";
    private const string PaleTin = "c4bbab";
    private const string Paper = "f3e6c8";
    private const string Ink = "14101a";
    private const string Wood = "7a5f42";

    // ---- Clatterpail -------------------------------------------------------------------------------------------

    /// <summary>A lunch pail with a dent, rivets and a handle that has fallen forward like a fringe.</summary>
    public static MeshSketch PailBody()
    {
        var sketch = new MeshSketch().In(Tin).At(0, 0, 0).Lathe(
            14, new(0.27f, -0.22f), new(0.31f, -0.2f), new(0.36f, 0.18f), new(0.41f, 0.2f), new(0.41f, 0.25f), new(0.34f, 0.25f), new(0.31f, 0.14f));
        sketch.In(PaleTin).At(0, -0.06f, 0).Lathe(14, new(0.31f, 0), new(0.355f, 0.015f), new(0.36f, 0.055f), new(0.33f, 0.07f));
        for (var side = -1; side <= 1; side += 2)
        {
            sketch.In(Iron).At(side * 0.38f, 0.12f, 0).Ball(0.075f, 0.12f, 8, 5);
        }

        // Angry brows of bent tin.
        sketch.In(Iron).At(-0.14f, 0.13f, 0.345f, -8, -14, -20).Box(0.21f, 0.05f, 0.06f, 0.015f);
        return sketch.In(Iron).At(0.15f, 0.13f, 0.345f, -8, 14, 20).Box(0.21f, 0.05f, 0.06f, 0.015f);
    }

    /// <summary>Its joint is at the back of the rim.</summary>
    public static MeshSketch PailLid() => new MeshSketch().In(PaleTin).At(0, 0, 0.38f)
        .Lathe(14, new(0.42f, 0), new(0.42f, 0.05f), new(0.3f, 0.12f), new(0.1f, 0.15f), new(0, 0.15f))
        .In(Iron).At(0, 0.17f, 0.38f).Ball(0.06f, 0.12f, 8, 5);

    public static MeshSketch PailHandle() => new MeshSketch().In(Iron).At(0, 0, 0)
        .Tube(6, new(-0.4f, 0, 0, 0.024f), new(-0.38f, 0.2f, 0, 0.024f), new(-0.2f, 0.36f, 0, 0.026f), new(0.2f, 0.36f, 0, 0.026f), new(0.38f, 0.2f, 0, 0.024f), new(0.4f, 0, 0, 0.024f));

    public static MeshSketch PailEyes() => new MeshSketch().In(Paper)
        .At(-0.14f, 0.03f, 0.315f).Ball(0.085f, 0.17f, 10, 6).At(0.15f, 0.02f, 0.31f).Ball(0.1f, 0.2f, 10, 6);

    public static MeshSketch PailPupils() => new MeshSketch().In(Ink)
        .At(-0.12f, 0.02f, 0.395f).Ball(0.036f, 0.075f, 8, 5).At(0.135f, 0.005f, 0.4f).Ball(0.036f, 0.075f, 8, 5);

    /// <summary>A spring with a foot, one metre long, hanging from its joint. It is squeezed along y.</summary>
    public static MeshSketch Spring()
    {
        const int turns = 4;
        const int knots = turns * 7;
        var coil = new Vector4[knots + 1];
        for (var knot = 0; knot <= knots; knot++)
        {
            var (sine, cosine) = MathF.SinCos(MathF.Tau * knot / 7);
            coil[knot] = new Vector4(cosine * 0.07f, -0.9f * knot / knots, sine * 0.07f, 0.02f);
        }

        return new MeshSketch().In(DarkIron).Tube(4, coil).In(Iron).At(0, -0.93f, 0.03f).Lathe(8, new(0.1f, -0.07f), new(0.1f, 0.0f), new(0.05f, 0.06f));
    }

    // ---- Lamplugger --------------------------------------------------------------------------------------------

    /// <summary>The head of a street lamp that tore itself loose: hood, cage and a rag of cable.</summary>
    public static MeshSketch LampHood()
    {
        var sketch = new MeshSketch().In(Iron).At(0, 0.2f, 0).Lathe(
            10, new(0.52f, 0), new(0.5f, 0.05f), new(0.2f, 0.34f), new(0.09f, 0.4f), new(0.07f, 0.55f), new(0.13f, 0.6f), new(0, 0.72f));
        sketch.In(Brass).At(0, 0.17f, 0).Lathe(10, new(0.5f, 0), new(0.55f, 0.01f), new(0.55f, 0.06f), new(0.5f, 0.07f));
        for (var bar = 0; bar < 5; bar++)
        {
            var (sine, cosine) = MathF.SinCos(MathF.Tau * (bar + 0.25f) / 5);
            sketch.In(Iron).At(0, 0, 0).Tube(
                5, new(cosine * 0.4f, 0.2f, sine * 0.4f, 0.024f), new(cosine * 0.38f, -0.1f, sine * 0.38f, 0.024f), new(cosine * 0.16f, -0.33f, sine * 0.16f, 0.024f));
        }

        sketch.In(Brass).At(0, -0.42f, 0).Lathe(8, new(0, 0), new(0.1f, 0.05f), new(0.19f, 0.1f), new(0.19f, 0.14f));
        return sketch.In(DarkIron).At(0, 0, 0).Tube(5, new(0, -0.4f, 0, 0.04f), new(0.08f, -0.62f, -0.05f, 0.035f), new(-0.02f, -0.8f, -0.02f, 0.03f), new(0.1f, -0.96f, 0.02f, 0.02f));
    }

    public static MeshSketch LampGlass() => new MeshSketch().At(0, -0.06f, 0).Ball(0.32f, 0.56f, 12, 8);

    /// <summary>Two narrow eyes on the glass.</summary>
    public static MeshSketch LampEyes() => new MeshSketch().In(Ink)
        .At(-0.12f, 0.0f, 0.31f, 0, -18, -24).Box(0.14f, 0.055f, 0.05f, 0.015f).At(0.12f, 0.0f, 0.31f, 0, 18, 24).Box(0.14f, 0.055f, 0.05f, 0.015f);

    /// <summary>An arm with a ladle, hanging from the shoulder.</summary>
    public static MeshSketch LampArm() => new MeshSketch().In(Iron).At(0, 0, 0)
        .Tube(6, new(0, 0, 0, 0.045f), new(0.2f, -0.18f, 0.02f, 0.04f), new(0.28f, -0.5f, 0.1f, 0.035f), new(0.26f, -0.62f, 0.22f, 0.03f))
        .In(Brass).At(0.26f, -0.72f, 0.3f).Lathe(10, new(0, -0.13f), new(0.12f, -0.1f), new(0.19f, 0.06f), new(0.17f, 0.06f), new(0.1f, -0.06f));

    // ---- Carboy ------------------------------------------------------------------------------------------------

    public static MeshSketch CarboyGlass() => new MeshSketch().At(0, 0, 0)
        .Lathe(14, new(0.2f, -0.42f), new(0.4f, -0.36f), new(0.47f, -0.1f), new(0.44f, 0.14f), new(0.24f, 0.36f), new(0.13f, 0.46f), new(0.13f, 0.6f));

    public static MeshSketch CarboyBasket()
    {
        var sketch = new MeshSketch();
        for (var hoop = 0; hoop < 3; hoop++)
        {
            sketch.In(Wood).At(0, -0.36f + hoop * 0.13f, 0).Lathe(14, new(0.46f, 0), new(0.51f, 0.01f), new(0.51f, 0.075f), new(0.46f, 0.085f));
        }

        sketch.In(Paper).At(0, -0.02f, 0.43f, -8).Box(0.42f, 0.34f, 0.05f, 0.015f);
        // A skull would be a cliché: a crossed-out cup.
        sketch.In(Ink).At(0, -0.03f, 0.462f, -8).Box(0.16f, 0.14f, 0.02f, 0.01f).At(0, -0.02f, 0.47f, -8, 0, 45).Box(0.36f, 0.045f, 0.02f, 0.008f);
        return sketch;
    }

    public static MeshSketch CarboyCork() => new MeshSketch().In(Wood).At(0, 0, 0).Lathe(8, new(0.11f, -0.06f), new(0.13f, 0.08f), new(0.1f, 0.12f));

    /// <summary>The porter's trolley under it, with the handle behind.</summary>
    public static MeshSketch CarboyTrolley() => new MeshSketch().In(Iron).At(0, -0.48f, 0.02f).Box(0.95f, 0.08f, 0.9f, 0.02f)
        .At(0, 0, 0).Tube(6, new(-0.38f, -0.48f, -0.42f, 0.03f), new(-0.36f, 0.4f, -0.62f, 0.03f), new(-0.2f, 0.52f, -0.68f, 0.03f), new(0.2f, 0.52f, -0.68f, 0.03f), new(0.36f, 0.4f, -0.62f, 0.03f), new(0.38f, -0.48f, -0.42f, 0.03f));

    public static MeshSketch CarboyWheel()
    {
        var sketch = new MeshSketch().In(DarkIron).At(0, 0, 0, 0, 0, 90).Lathe(12, new(0.14f, -0.045f), new(0.19f, -0.04f), new(0.19f, 0.04f), new(0.14f, 0.045f));
        for (var spoke = 0; spoke < 3; spoke++)
        {
            sketch.In(Brass).At(0, 0, 0, spoke * 60).Box(0.05f, 0.3f, 0.045f, 0.01f);
        }

        return sketch;
    }

    // ---- Boilerback --------------------------------------------------------------------------------------------

    public static MeshSketch BoilerBody()
    {
        var sketch = new MeshSketch().In(Iron).At(0, 0, 0).Lathe(
            16, new(0.6f, -0.72f), new(0.86f, -0.6f), new(0.95f, -0.1f), new(0.88f, 0.42f), new(0.62f, 0.78f), new(0.3f, 0.92f), new(0, 0.95f));
        foreach (var height in (ReadOnlySpan<float>)[-0.5f, 0.36f])
        {
            sketch.In(DarkIron).At(0, height, 0).Lathe(16, new(0.84f, 0), new(0.96f, 0.01f), new(0.96f, 0.1f), new(0.84f, 0.11f));
        }

        // Two crooked stacks on its back.
        sketch.In(Rust).At(-0.34f, 0.55f, -0.42f, -16, 0, 8).Lathe(10, new(0.17f, 0), new(0.13f, 0.75f), new(0.19f, 0.78f), new(0.19f, 0.92f), new(0.11f, 0.92f));
        sketch.In(Rust).At(0.36f, 0.5f, -0.4f, -18, 0, -10).Lathe(10, new(0.2f, 0), new(0.15f, 0.95f), new(0.22f, 0.98f), new(0.22f, 1.14f), new(0.13f, 1.14f));
        // A gauge and the shoulders.
        sketch.In(Paper).At(0.44f, 0.5f, 0.63f, 58, 34).Lathe(10, new(0.15f, 0), new(0.15f, 0.05f));
        sketch.In(DarkIron).At(-0.92f, 0.28f, 0).Ball(0.27f, 0.5f, 10, 6).At(0.92f, 0.28f, 0).Ball(0.27f, 0.5f, 10, 6);
        return sketch;
    }

    /// <summary>The slit it looks through.</summary>
    public static MeshSketch BoilerEyes() => new MeshSketch().At(-0.2f, 0.58f, 0.68f, -34, -8, -10).Box(0.24f, 0.085f, 0.08f, 0.02f)
        .At(0.17f, 0.58f, 0.69f, -34, 8, 10).Box(0.24f, 0.085f, 0.08f, 0.02f);

    public static MeshSketch BoilerFire() => new MeshSketch().At(0, -0.12f, 0.84f).Box(0.86f, 0.84f, 0.18f, 0.12f);

    /// <summary>The riveted door that is its armour. The joint is the hinge on the left.</summary>
    public static MeshSketch BoilerDoor()
    {
        var sketch = new MeshSketch().In(Rust).At(0.55f, 0, 0).Box(1.15f, 1.2f, 0.14f, 0.05f);
        foreach (var height in (ReadOnlySpan<float>)[-0.38f, 0.38f])
        {
            sketch.In(DarkIron).At(0.5f, height, 0.07f).Box(1.2f, 0.15f, 0.08f, 0.02f);
            for (var rivet = 0; rivet < 4; rivet++)
            {
                sketch.In(Brass).At(0.13f + rivet * 0.28f, height, 0.12f).Ball(0.045f, 0.07f, 6, 4);
            }
        }

        // A wheel to lock it.
        sketch.In(Brass).At(0.62f, 0, 0.17f, 90).Lathe(12, new(0.15f, -0.03f), new(0.24f, -0.03f), new(0.24f, 0.03f), new(0.15f, 0.03f), new(0.15f, -0.03f));
        return sketch.In(Brass).At(0.62f, 0, 0.17f).Box(0.42f, 0.06f, 0.05f, 0.01f).Box(0.06f, 0.42f, 0.05f, 0.01f);
    }

    /// <summary>An arm like a hammer, hanging from the shoulder.</summary>
    public static MeshSketch BoilerArm() => new MeshSketch().In(DarkIron).At(0, 0, 0)
        .Tube(8, new(0, 0, 0, 0.13f), new(0, -0.42f, 0.1f, 0.12f), new(0, -0.7f, 0.22f, 0.14f))
        .In(Iron).At(0, -0.86f, 0.28f, -20).Box(0.4f, 0.4f, 0.5f, 0.07f)
        .In(Rust).At(0, -0.98f, 0.33f, -20).Box(0.46f, 0.13f, 0.56f, 0.04f);

    public static MeshSketch BoilerLeg() => new MeshSketch().In(DarkIron).At(0, 0, 0)
        .Tube(8, new(0, 0.1f, 0, 0.17f), new(0, -0.24f, 0.02f, 0.13f)).In(Iron).At(0, -0.32f, 0.08f).Box(0.42f, 0.17f, 0.62f, 0.05f);

    // ---- The Foreman -------------------------------------------------------------------------------------------

    /// <summary>Feet at the origin, the shoulders at 4 metres.</summary>
    public static MeshSketch ForemanBody()
    {
        var sketch = new MeshSketch().In(Iron).At(0, 0, 0).Lathe(
            18, new(1.7f, 0), new(2.15f, 0.25f), new(2.2f, 1.2f), new(1.95f, 2.6f), new(2.1f, 3.5f), new(1.75f, 4.15f), new(0.9f, 4.4f), new(0, 4.45f));
        foreach (var band in (ReadOnlySpan<Vector2>)[new(2.2f, 0.55f), new(2.06f, 3.15f)])
        {
            sketch.In(DarkIron).At(0, band.Y, 0).Lathe(18, new(band.X - 0.12f, 0), new(band.X + 0.07f, 0.02f), new(band.X + 0.07f, 0.24f), new(band.X - 0.12f, 0.26f));
        }

        for (var stack = -1; stack <= 1; stack += 2)
        {
            sketch.In(Rust).At(stack * 1.15f, 3.7f, -0.9f, -8, 0, stack * -9).Lathe(12, new(0.42f, 0), new(0.32f, 2.5f), new(0.46f, 2.6f), new(0.46f, 2.95f), new(0.28f, 2.95f));
            sketch.In(DarkIron).At(stack * 2.15f, 3.35f, 0).Ball(0.75f, 1.35f, 12, 7);
        }

        // A waistcoat of plates, and the frame of the furnace.
        for (var plate = -1; plate <= 1; plate += 2)
        {
            sketch.In(Rust).At(plate * 1.42f, 2.05f, 1.38f, 0, plate * 40).Box(0.75f, 1.9f, 0.16f, 0.05f);
            sketch.In(Brass).At(plate * 1.42f, 2.75f, 1.5f, 0, plate * 40).Ball(0.09f, 0.14f, 6, 4).At(plate * 1.42f, 1.45f, 1.5f, 0, plate * 40).Ball(0.09f, 0.14f, 6, 4);
        }

        sketch.In(DarkIron).At(0, 3.02f, 2.0f).Box(2.36f, 0.3f, 0.75f, 0.08f).At(0, 0.98f, 2.05f).Box(2.36f, 0.3f, 0.75f, 0.08f);
        return sketch.At(-1.08f, 2, 2.0f).Box(0.26f, 2.2f, 0.75f, 0.06f).At(1.08f, 2, 2.0f).Box(0.26f, 2.2f, 0.75f, 0.06f);
    }

    /// <summary>A station clock for a head, cracked from one to seven, under a foreman's bowler. The origin is the middle of the clock.</summary>
    public static MeshSketch ForemanHead()
    {
        var sketch = new MeshSketch().In(DarkIron).At(0, 0, 0, 90).Lathe(20, new(0.95f, -0.5f), new(1.08f, -0.3f), new(1.08f, 0.14f), new(0.92f, 0.2f), new(0.9f, 0.1f));
        sketch.In(Paper).At(0, 0, 0.1f, 90).Lathe(20, new(0.9f, 0), new(0.88f, 0.04f));
        for (var hour = 0; hour < 12; hour++)
        {
            var (sine, cosine) = MathF.SinCos(MathF.Tau * hour / 12);
            sketch.In(Ink).At(sine * 0.74f, cosine * 0.74f, 0.15f, 0, 0, -hour * 30).Box(hour % 3 == 0 ? 0.075f : 0.04f, hour % 3 == 0 ? 0.2f : 0.13f, 0.03f, 0.008f);
        }

        // The crack.
        sketch.In(Ink).At(0, 0, 0).Tube(4, new(0.52f, 0.7f, 0.15f, 0.018f), new(0.3f, 0.34f, 0.155f, 0.022f), new(0.36f, 0.12f, 0.155f, 0.02f), new(0.1f, -0.1f, 0.155f, 0.02f), new(0.05f, -0.42f, 0.155f, 0.018f), new(-0.3f, -0.72f, 0.15f, 0.012f));
        // Bowler hat, a size too small.
        sketch.In(DarkIron).At(0.12f, 0.98f, -0.08f, -6, 0, -10).Lathe(16, new(0.98f, 0), new(1.0f, 0.05f), new(0.66f, 0.08f), new(0.64f, 0.42f), new(0.42f, 0.66f), new(0, 0.74f));
        return sketch.In(Rust).At(0.12f, 1.06f, -0.08f, -6, 0, -10).Lathe(16, new(0.66f, 0), new(0.69f, 0.02f), new(0.68f, 0.16f), new(0.64f, 0.18f));
    }

    /// <summary>Two slits on the dial.</summary>
    public static MeshSketch ForemanEyes() => new MeshSketch().In(Ink)
        .At(-0.33f, 0.2f, 0.17f, 0, 0, -20).Box(0.36f, 0.13f, 0.06f, 0.02f).At(0.33f, 0.2f, 0.17f, 0, 0, 20).Box(0.36f, 0.13f, 0.06f, 0.02f);

    /// <summary>One hand of the clock, pointing up from the middle.</summary>
    public static MeshSketch ClockHand(float length, float breadth) => new MeshSketch().In(Ink)
        .At(0, length / 2, 0).Box(breadth, length, 0.035f, 0.01f).At(0, length, 0, 0, 0, 45).Box(breadth * 2f, breadth * 2f, 0.035f, 0.01f).At(0, 0, 0, 90).Lathe(10, new(breadth * 1.5f, -0.02f), new(breadth * 1.5f, 0.03f));

    public static MeshSketch ForemanFire() => new MeshSketch().At(0, 0, 0).Box(1.95f, 1.8f, 0.2f, 0.15f);

    /// <summary>Half of the furnace door, hinged at the origin and closed towards +x.</summary>
    public static MeshSketch ForemanDoor()
    {
        var sketch = new MeshSketch().In(Rust).At(0.5f, 0, 0).Box(0.98f, 1.84f, 0.16f, 0.05f);
        foreach (var height in (ReadOnlySpan<float>)[-0.6f, 0.6f])
        {
            sketch.In(DarkIron).At(0.45f, height, 0.09f).Box(0.95f, 0.2f, 0.09f, 0.03f);
            sketch.In(Brass).At(0.2f, height, 0.15f).Ball(0.055f, 0.09f, 6, 4).At(0.72f, height, 0.15f).Ball(0.055f, 0.09f, 6, 4);
        }

        return sketch.In(Brass).At(0.85f, 0, 0.14f).Box(0.1f, 0.42f, 0.12f, 0.03f);
    }

    /// <summary>One metre of crane, along −y from the joint. It is stretched to the length it needs.</summary>
    public static MeshSketch CraneBeam()
    {
        var sketch = new MeshSketch().In(Iron).At(-0.2f, -0.5f, 0).Box(0.13f, 1, 0.34f, 0.03f).At(0.2f, -0.5f, 0).Box(0.13f, 1, 0.34f, 0.03f);
        return sketch.In(DarkIron).At(0, -0.25f, 0, 0, 0, 40).Box(0.5f, 0.09f, 0.24f, 0.02f).At(0, -0.72f, 0, 0, 0, -40).Box(0.5f, 0.09f, 0.24f, 0.02f);
    }

    /// <summary>The stamp at the end of the arm. Its middle is the knuckle.</summary>
    public static MeshSketch ForemanFist() => new MeshSketch().In(Iron).At(0, 0.05f, 0).Box(1.05f, 0.85f, 1.05f, 0.14f)
        .In(DarkIron).At(0, 0.55f, 0).Lathe(10, new(0.42f, 0), new(0.3f, 0.3f)).In(Rust).At(0, -0.5f, 0).Box(1.25f, 0.28f, 1.25f, 0.07f)
        .In(Brass).At(-0.3f, 0.12f, 0.53f).Ball(0.08f, 0.12f, 6, 4).At(0.3f, 0.12f, 0.53f).Ball(0.08f, 0.12f, 6, 4);

    // ---- What is left of them ----------------------------------------------------------------------------------

    public const int ScrapShapes = 4;

    /// <summary>A bent plate, a cog, a spring and a bolt.</summary>
    public static MeshSketch Scrap(int shape, string hex)
    {
        var sketch = new MeshSketch().In(hex);
        switch (shape)
        {
            case 0:
                return sketch.At(-0.09f, 0, 0, 0, 0, 24).Box(0.24f, 0.05f, 0.26f, 0.015f).At(0.1f, 0.01f, 0, 0, 0, -30).Box(0.2f, 0.05f, 0.24f, 0.015f);
            case 1:
                for (var tooth = 0; tooth < 4; tooth++)
                {
                    sketch.At(0, 0, 0, 0, tooth * 45).Box(0.34f, 0.07f, 0.07f, 0.01f);
                }

                return sketch.At(0, 0, 0).Lathe(10, new(0.13f, -0.04f), new(0.13f, 0.04f));
            case 2:
                return sketch.At(0, 0, 0).Tube(5, new(0.09f, -0.14f, 0, 0.022f), new(-0.08f, -0.08f, 0.03f, 0.022f), new(0.09f, -0.01f, 0, 0.022f), new(-0.08f, 0.05f, 0.03f, 0.022f), new(0.09f, 0.12f, 0, 0.022f));
            default:
                return sketch.At(0, 0, 0).Lathe(6, new(0.06f, -0.13f), new(0.06f, 0.05f), new(0.11f, 0.06f), new(0.11f, 0.13f));
        }
    }
}
