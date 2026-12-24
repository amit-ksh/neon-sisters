using System;
using System.Numerics;

namespace NeonSisters.Fx;

/// <summary>
/// The parts of the two sisters (docs/CHARACTERS.md). The origin of each part is its joint; limbs hang down from it.
/// They look along +z, so the right hand is at −x. Left and right limbs share one shape.
/// </summary>
public static class SisterSketches
{
    private const string Mustard = "e0a526";
    private const string DeepMustard = "b97f1c";
    private const string Brick = "a8432f";
    private const string Cream = "f3e6c8";
    private const string Spruce = "2e6e62";
    private const string Copper = "b5562b";
    private const string TansySkin = "9a5f3c";
    private const string Tin = "a59c8f";
    private const string PaleTin = "c4bbab";
    private const string Flower = "f2cf4a";
    private const string Stocking = "5a4238";

    private const string Bottle = "1f4a3d";
    private const string LightBottle = "2f6451";
    private const string Bone = "d9cdb4";
    private const string Oxblood = "7a2230";
    private const string Brass = "c2913f";
    private const string DarkBrass = "8d6428";
    private const string OldBronze = "76552a";
    private const string Iron = "2c2f36";
    private const string OdaSkin = "8a5232";
    private const string Leather = "6b4a34";
    private const string Hair = "1c1416";
    private const string Wood = "7a5f42";
    private const string Ink = "14101a";

    // ---- Tansy -------------------------------------------------------------------------------------------------

    /// <summary>The upper half of the raincoat, with odd buttons, the scarf and the strap of the satchel.</summary>
    public static MeshSketch TansyTorso()
    {
        var sketch = new MeshSketch().In(Mustard).At(0, 0, 0).Stretch(1, 1, 0.9f).Lathe(
            14, new(0.21f, -0.06f), new(0.225f, 0.05f), new(0.235f, 0.17f), new(0.215f, 0.28f), new(0.15f, 0.36f), new(0.08f, 0.40f));
        // The front flap, and three buttons nobody would sell together.
        sketch.In(DeepMustard).At(0.035f, 0.14f, 0.205f, -2).Box(0.05f, 0.36f, 0.02f, 0.008f);
        sketch.In(Brick).At(0.03f, 0.25f, 0.215f, 90).Lathe(8, new(0.026f, 0), new(0.022f, 0.02f), new(0, 0.022f));
        sketch.In(Cream).At(0.035f, 0.14f, 0.222f, 90).Lathe(7, new(0.032f, 0), new(0.026f, 0.02f), new(0, 0.022f));
        sketch.In(Spruce).At(0.03f, 0.03f, 0.212f, 90).Lathe(6, new(0.024f, 0), new(0.02f, 0.02f), new(0, 0.022f));
        // Scarf: two fat turns and a tail that hangs down her back.
        sketch.In(Brick).At(0, 0.365f, 0).Stretch(1, 1, 0.95f).Lathe(12, new(0.10f, -0.03f), new(0.165f, -0.02f), new(0.175f, 0.02f), new(0.14f, 0.06f), new(0.09f, 0.065f));
        sketch.In(Brick).At(0.02f, 0.40f, 0.01f, 8, 0, 6).Lathe(12, new(0.10f, -0.02f), new(0.15f, -0.01f), new(0.15f, 0.025f), new(0.10f, 0.045f));
        sketch.In(Brick).At(0, 0, 0).Ribbon(Vector3.UnitX, new(0.08f, 0.38f, -0.15f, 0.10f), new(0.11f, 0.24f, -0.25f, 0.12f), new(0.10f, 0.08f, -0.27f, 0.13f), new(0.13f, -0.06f, -0.31f, 0.11f));
        // The strap runs from her right shoulder to her left hip.
        return sketch.In(Spruce).At(0, 0, 0).Ribbon(
            new Vector3(0.6f, 0.8f, 0), new(-0.14f, 0.34f, 0.07f, 0.045f), new(-0.09f, 0.25f, 0.215f, 0.045f), new(0.05f, 0.1f, 0.24f, 0.045f), new(0.19f, -0.03f, 0.16f, 0.045f), new(0.24f, -0.08f, 0.02f, 0.045f),
            new(0.17f, 0.02f, -0.19f, 0.045f), new(-0.02f, 0.2f, -0.235f, 0.045f), new(-0.14f, 0.34f, -0.08f, 0.045f));
    }

    /// <summary>The lower half of the raincoat is a bell. Its joint is the waist.</summary>
    public static MeshSketch TansySkirt() => new MeshSketch().In(Mustard).At(0, 0, 0)
        .Lathe(
            16, new(0.36f, -0.35f), new(0.40f, -0.36f), new(0.345f, -0.24f), new(0.27f, -0.1f), new(0.215f, 0.03f), new(0.15f, 0.05f))
        .In(Cream).At(0, 0, 0).Lathe(16, new(0.36f, -0.375f), new(0.415f, -0.37f), new(0.405f, -0.325f), new(0.35f, -0.32f))
        .In(DeepMustard).At(0.05f, -0.16f, 0.30f, -24).Box(0.05f, 0.34f, 0.018f, 0.008f)
        .In(DeepMustard).At(-0.2f, -0.13f, 0.22f, -20, -40).Box(0.13f, 0.03f, 0.03f, 0.01f);

    /// <summary>Full of jam jars, one of them open. Hangs at her left hip.</summary>
    public static MeshSketch TansySatchel()
    {
        var sketch = new MeshSketch().In(Spruce).At(0, -0.09f, 0).Box(0.12f, 0.2f, 0.27f, 0.03f);
        sketch.In("3b8475").At(0.045f, -0.05f, 0, 0, 0, 4).Box(0.05f, 0.14f, 0.28f, 0.015f);
        for (var jar = -1; jar <= 1; jar++)
        {
            sketch.In("8f3554").At(0, 0.03f, jar * 0.082f, jar * 9).Lathe(8, new(0.036f, -0.06f), new(0.04f, 0.02f), new(0.033f, 0.045f));
            sketch.In(jar == 0 ? Cream : Brick).At(0, 0.075f, jar * 0.09f, jar * 9).Lathe(8, new(0.04f, 0), new(0.04f, 0.02f), new(0.02f, 0.028f));
        }

        return sketch;
    }

    /// <summary>Head and the puff of curls. The joint is the neck.</summary>
    public static MeshSketch TansyHead()
    {
        var sketch = new MeshSketch().In(TansySkin).At(0, 0.17f, 0).Stretch(1, 1, 0.96f).Ball(0.175f, 0.36f, 16, 10);
        sketch.At(0, -0.03f, 0).Lathe(8, new(0.07f, 0), new(0.07f, 0.06f));
        Span<(float X, float Y, float Z, float Radius)> curls =
        [
            (-0.18f, 0.2f, -0.03f, 0.10f), (0.18f, 0.2f, -0.03f, 0.10f), (-0.215f, 0.09f, -0.06f, 0.105f), (0.215f, 0.09f, -0.06f, 0.105f),
            (-0.15f, 0.02f, -0.12f, 0.105f), (0.15f, 0.02f, -0.12f, 0.105f), (0, 0.05f, -0.18f, 0.13f), (-0.11f, 0.17f, -0.17f, 0.125f),
            (0.11f, 0.17f, -0.17f, 0.125f), (0, 0.27f, -0.13f, 0.12f), (-0.13f, 0.29f, 0.07f, 0.062f), (0.10f, 0.30f, 0.10f, 0.058f), (-0.02f, 0.31f, 0.125f, 0.05f)
        ];
        foreach (var curl in curls)
        {
            sketch.In(Copper).At(curl.X, curl.Y, curl.Z).Ball(curl.Radius, curl.Radius * 1.9f, 9, 6);
        }

        return sketch;
    }

    /// <summary>A colander worn as a helmet, with a sprig of flowers behind one handle.</summary>
    public static MeshSketch TansyColander()
    {
        var sketch = new MeshSketch().In(Tin).At(0, 0, 0).Lathe(
            16, new(0.185f, 0.0f), new(0.24f, 0), new(0.24f, 0.022f), new(0.205f, 0.03f), new(0.195f, 0.09f), new(0.15f, 0.15f), new(0.09f, 0.172f), new(0.09f, 0.195f), new(0.07f, 0.195f), new(0.06f, 0.178f), new(0, 0.18f));
        // Its holes, in two rows.
        for (var hole = 0; hole < 18; hole++)
        {
            var (sine, cosine) = MathF.SinCos(MathF.Tau * (hole + (hole % 2 == 0 ? 0 : 0.1f)) / 18);
            var isUpper = hole % 2 == 0;
            var (radius, height) = isUpper ? (0.172f, 0.122f) : (0.2f, 0.07f);
            sketch.In(Ink).At(sine * radius, height, cosine * radius).Ball(0.012f, 0.024f, 5, 4);
        }

        for (var side = -1; side <= 1; side += 2)
        {
            sketch.In(PaleTin).At(0, 0, 0).Tube(5, new(side * 0.22f, 0.012f, -0.06f, 0.012f), new(side * 0.29f, 0.012f, -0.05f, 0.012f), new(side * 0.29f, 0.012f, 0.05f, 0.012f), new(side * 0.22f, 0.012f, 0.06f, 0.012f));
        }

        Span<(float X, float Y, float Z)> flowers = [(0.2f, 0.17f, 0.03f), (0.245f, 0.13f, -0.02f), (0.24f, 0.21f, -0.035f)];
        foreach (var flower in flowers)
        {
            sketch.In(Spruce).At(0, 0, 0).Tube(4, new(0.21f, 0.02f, 0, 0.007f), new(flower.X, flower.Y, flower.Z, 0.006f));
            for (var petal = 0; petal < 5; petal++)
            {
                var (sine, cosine) = MathF.SinCos(MathF.Tau * petal / 5);
                sketch.In(Flower).At(flower.X + cosine * 0.021f, flower.Y + 0.008f, flower.Z + sine * 0.021f).Ball(0.017f, 0.022f, 5, 4);
            }

            sketch.In(Copper).At(flower.X, flower.Y + 0.015f, flower.Z).Ball(0.012f, 0.02f, 5, 4);
        }

        return sketch;
    }

    public static MeshSketch TansyUpperArm() => new MeshSketch().In(Mustard).At(0, 0, 0)
        .Tube(9, new(0, 0.03f, 0, 0.05f), new(0, 0, 0, 0.082f), new(0, -0.12f, 0, 0.08f), new(0, -0.24f, 0, 0.075f));

    /// <summary>The sleeve gets wide at its end, with a hand far too small for it.</summary>
    public static MeshSketch TansyForearm() => new MeshSketch().In(Mustard).At(0, 0, 0)
        .Tube(9, new(0, 0.03f, 0, 0.05f), new(0, 0, 0, 0.074f), new(0, -0.14f, 0, 0.088f), new(0, -0.19f, 0, 0.094f))
        .In(Cream).At(0, -0.205f, 0).Lathe(9, new(0.07f, -0.012f), new(0.1f, -0.012f), new(0.1f, 0.018f), new(0.07f, 0.02f));

    public static MeshSketch TansyHand() => Hand(TansySkin, 0.046f);

    public static MeshSketch TansyThigh() => new MeshSketch().In(Stocking).At(0, 0, 0)
        .Tube(8, new(0, 0, 0, 0.075f), new(0, -0.13f, 0, 0.068f), new(0, -0.255f, 0, 0.062f));

    /// <summary>The boot starts right below the knee and is a size too wide.</summary>
    public static MeshSketch TansyShin() => new MeshSketch().In(Stocking).At(0, 0, 0).Ball(0.062f, 0.12f, 8, 5)
        .In(Brick).At(0, 0, 0).Lathe(10, new(0.075f, -0.275f), new(0.085f, -0.2f), new(0.102f, -0.06f), new(0.085f, -0.055f))
        .In(Cream).At(0, 0, 0).Lathe(10, new(0.09f, -0.085f), new(0.108f, -0.082f), new(0.11f, -0.055f), new(0.09f, -0.05f));

    public static MeshSketch TansyFoot() => new MeshSketch().In(Brick).At(0, -0.03f, 0.055f).Stretch(1, 1, 1.65f).Ball(0.092f, 0.13f, 10, 6)
        .In(Brick).At(0, 0.01f, 0).Lathe(10, new(0.085f, -0.06f), new(0.078f, 0.04f))
        .In(Iron).At(0, -0.082f, 0.05f).Stretch(1, 1, 1.75f).Lathe(10, new(0.088f, -0.018f), new(0.094f, 0.004f), new(0.08f, 0.012f));

    /// <summary>The Rivet Kettle: a brass kettle on an umbrella handle. It spits along +z.</summary>
    public static MeshSketch Kettle()
    {
        var sketch = new MeshSketch().In(Copper).At(0, 0.03f, 0.08f, 90).Lathe(
            12, new(0.06f, -0.13f), new(0.115f, -0.11f), new(0.14f, -0.03f), new(0.13f, 0.05f), new(0.075f, 0.12f), new(0.045f, 0.13f));
        // The spout, with a brass mouth.
        sketch.In(Copper).At(0, 0, 0).Tube(9, new(0, 0.035f, 0.17f, 0.062f), new(0, 0.05f, 0.27f, 0.045f), new(0, 0.07f, 0.4f, 0.04f));
        sketch.In(Brass).At(0, 0.07f, 0.40f, 90).Lathe(9, new(0.035f, 0), new(0.058f, 0.005f), new(0.062f, 0.05f), new(0.04f, 0.06f), new(0.03f, 0.02f), new(0, 0.02f));
        sketch.In(Brass).At(0, 0.03f, 0.05f, 90).Lathe(12, new(0.13f, -0.016f), new(0.15f, -0.01f), new(0.15f, 0.014f), new(0.13f, 0.02f));
        // Lid with a knob, and the bow of the handle over it.
        sketch.In(Brass).At(0, 0.155f, 0.07f).Lathe(9, new(0.075f, 0), new(0.07f, 0.018f), new(0.02f, 0.035f), new(0.024f, 0.06f), new(0, 0.068f));
        sketch.In(DarkBrass).At(0, 0, 0).Tube(6, new(0, 0.1f, -0.05f, 0.013f), new(0, 0.25f, -0.03f, 0.013f), new(0, 0.29f, 0.07f, 0.015f), new(0, 0.24f, 0.17f, 0.013f), new(0, 0.1f, 0.18f, 0.013f));
        // The umbrella handle: a stick with a hook. The left hand holds a knob below the belly.
        sketch.In(Wood).At(0, 0, 0).Tube(
            7, new(0, 0.02f, -0.03f, 0.022f), new(0, -0.01f, -0.2f, 0.02f), new(0, -0.02f, -0.32f, 0.022f), new(0, -0.05f, -0.39f, 0.022f), new(0, -0.11f, -0.4f, 0.022f), new(0, -0.15f, -0.35f, 0.02f));
        return sketch.In(Wood).At(0.02f, -0.135f, 0.05f).Lathe(8, new(0.018f, -0.05f), new(0.026f, -0.02f), new(0.02f, 0.05f));
    }

    // ---- Oda ---------------------------------------------------------------------------------------------------

    /// <summary>A greatcoat with shoulders like a door frame, the apron and a sash. The joint is the waist.</summary>
    public static MeshSketch OdaTorso()
    {
        var sketch = new MeshSketch().In(Bottle).At(0, 0, 0).Stretch(1, 1, 0.66f).Lathe(
            12, new(0.215f, -0.06f), new(0.225f, 0.06f), new(0.27f, 0.24f), new(0.29f, 0.36f), new(0.22f, 0.45f), new(0.09f, 0.49f));
        for (var side = -1; side <= 1; side += 2)
        {
            sketch.In(LightBottle).At(side * 0.25f, 0.425f, 0, 0, 0, side * -10).Box(0.22f, 0.07f, 0.25f, 0.03f);
            // Lapels.
            sketch.In(LightBottle).At(side * 0.085f, 0.3f, 0.185f, -6, side * 16, side * -14).Box(0.075f, 0.3f, 0.025f, 0.01f);
        }

        sketch.In(Bone).At(0, 0.35f, 0.16f, -14).Box(0.12f, 0.2f, 0.05f, 0.015f);
        sketch.In(Leather).At(0, 0.12f, 0.158f, -2).Box(0.19f, 0.3f, 0.035f, 0.012f);
        sketch.In(Oxblood).At(0, 0, 0).Stretch(1, 1, 0.68f).Lathe(12, new(0.2f, -0.055f), new(0.245f, -0.045f), new(0.25f, 0.02f), new(0.21f, 0.035f));
        sketch.In(Brass).At(0, -0.01f, 0.17f).Box(0.07f, 0.06f, 0.02f, 0.01f);
        // High collar.
        return sketch.In(LightBottle).At(0, 0.46f, -0.01f).Stretch(1, 1, 0.85f).Lathe(10, new(0.13f, -0.03f), new(0.15f, 0.03f), new(0.145f, 0.07f), new(0.115f, 0.06f), new(0.1f, 0));
    }

    /// <summary>The coat falls straight down to the shins, with the leather apron in front.</summary>
    public static MeshSketch OdaSkirt() => new MeshSketch().In(Bottle).At(0, 0, 0).Stretch(1, 1, 0.8f)
        .Lathe(12, new(0.29f, -0.61f), new(0.33f, -0.62f), new(0.295f, -0.4f), new(0.245f, -0.15f), new(0.22f, 0.02f), new(0.14f, 0.04f))
        .In(LightBottle).At(0, 0, 0).Stretch(1, 1, 0.8f).Lathe(12, new(0.29f, -0.635f), new(0.34f, -0.63f), new(0.332f, -0.585f), new(0.29f, -0.58f))
        .In(Leather).At(0, -0.23f, 0.215f, -8).Box(0.26f, 0.44f, 0.03f, 0.012f)
        .In("543824").At(0.05f, -0.2f, 0.232f, -8).Box(0.11f, 0.1f, 0.03f, 0.01f)
        .In(Oxblood).At(0, 0, 0).Ribbon(Vector3.UnitX, new(0.14f, 0, 0.17f, 0.07f), new(0.15f, -0.18f, 0.225f, 0.08f), new(0.165f, -0.36f, 0.25f, 0.07f))
        // The slit at the back.
        .In(Ink).At(0, -0.4f, -0.236f, 8).Box(0.014f, 0.4f, 0.02f, 0.004f);

    public static MeshSketch OdaHead()
    {
        var sketch = new MeshSketch().In(OdaSkin).At(0, 0.17f, 0).Stretch(0.94f, 1, 0.98f).Ball(0.158f, 0.36f, 16, 10);
        sketch.At(0, 0.055f, 0.02f).Stretch(1.08f, 1, 1).Ball(0.105f, 0.16f, 12, 6);
        sketch.At(0, -0.05f, 0).Lathe(8, new(0.075f, 0), new(0.07f, 0.1f));
        for (var side = -1; side <= 1; side += 2)
        {
            sketch.In(OdaSkin).At(side * 0.15f, 0.15f, -0.01f).Stretch(0.5f, 1, 1).Ball(0.036f, 0.08f, 6, 5);
            sketch.In(Brass).At(side * 0.162f, 0.105f, -0.005f).Ball(0.014f, 0.028f, 6, 4);
        }

        // Cropped hair under the scarf.
        sketch.In(Hair).At(0, 0.175f, -0.022f).Stretch(1, 1, 0.98f).Ball(0.158f, 0.3f, 14, 8);
        // The scarf sits low on the forehead and is knotted at the back.
        sketch.In(Oxblood).At(0, 0.225f, -0.012f, -10).Lathe(
            14, new(0.12f, 0.0f), new(0.17f, 0.005f), new(0.172f, 0.05f), new(0.155f, 0.1f), new(0.1f, 0.145f), new(0, 0.16f));
        sketch.In("9a3040").At(0, 0.228f, -0.012f, -10).Lathe(14, new(0.13f, 0), new(0.18f, 0.004f), new(0.18f, 0.03f), new(0.13f, 0.036f));
        sketch.In(Oxblood).At(0, 0.2f, -0.185f).Stretch(1.3f, 1, 0.9f).Ball(0.042f, 0.075f, 8, 5);
        sketch.At(0, 0, 0).Ribbon(new Vector3(1, 0.3f, 0), new(-0.02f, 0.2f, -0.19f, 0.05f), new(-0.06f, 0.1f, -0.235f, 0.075f), new(-0.075f, -0.03f, -0.245f, 0.06f));
        return sketch.Ribbon(new Vector3(1, -0.3f, 0), new(0.02f, 0.2f, -0.19f, 0.05f), new(0.065f, 0.12f, -0.24f, 0.07f), new(0.09f, 0.02f, -0.26f, 0.055f));
    }

    /// <summary>The sleeve is rolled up over the elbow.</summary>
    public static MeshSketch OdaUpperArm() => new MeshSketch().In(Bottle).At(0, 0, 0)
        .Tube(9, new(0, 0.04f, 0, 0.055f), new(0, 0, 0, 0.09f), new(0, -0.14f, 0, 0.083f), new(0, -0.25f, 0, 0.08f))
        .In(Bone).At(0, -0.255f, 0).Lathe(9, new(0.06f, -0.035f), new(0.092f, -0.032f), new(0.098f, 0.0f), new(0.092f, 0.035f), new(0.06f, 0.04f));

    public static MeshSketch OdaForearm()
    {
        var sketch = new MeshSketch().In(OdaSkin).At(0, 0, 0).Tube(9, new(0, 0.03f, 0, 0.04f), new(0, 0, 0, 0.062f), new(0, -0.1f, 0, 0.066f), new(0, -0.3f, 0, 0.046f));
        // Wrapped wrists.
        for (var turn = 0; turn < 3; turn++)
        {
            sketch.In(Bone).At(0, -0.2f - turn * 0.036f, 0, turn % 2 == 0 ? 5 : -5).Lathe(9, new(0.05f, -0.018f), new(0.062f, -0.014f), new(0.061f, 0.014f), new(0.05f, 0.018f));
        }

        return sketch;
    }

    public static MeshSketch OdaHand() => Hand(OdaSkin, 0.055f)
        .In(Bone).At(0, 0.02f, 0).Lathe(9, new(0.05f, -0.018f), new(0.061f, -0.014f), new(0.06f, 0.014f), new(0.05f, 0.018f));

    public static MeshSketch OdaThigh() => new MeshSketch().In("3a3436").At(0, 0, 0)
        .Tube(8, new(0, 0, 0, 0.095f), new(0, -0.2f, 0, 0.088f), new(0, -0.42f, 0, 0.074f));

    public static MeshSketch OdaShin() => new MeshSketch().In("3a3436").At(0, 0, 0).Ball(0.076f, 0.15f, 8, 5)
        .In(Iron).At(0, 0, 0).Lathe(9, new(0.066f, -0.44f), new(0.076f, -0.32f), new(0.09f, -0.14f), new(0.07f, -0.02f))
        .In(Leather).At(0, -0.13f, 0).Lathe(9, new(0.08f, -0.018f), new(0.1f, -0.015f), new(0.1f, 0.015f), new(0.08f, 0.018f));

    public static MeshSketch OdaFoot() => new MeshSketch().In(Iron).At(0, -0.035f, 0.055f).Stretch(1, 1, 1.75f).Ball(0.083f, 0.125f, 10, 6)
        .In(Iron).At(0, 0.02f, 0).Lathe(9, new(0.078f, -0.08f), new(0.07f, 0.04f))
        .In(Ink).At(0, -0.084f, 0.05f).Stretch(1, 1, 1.8f).Lathe(10, new(0.082f, -0.016f), new(0.088f, 0.006f), new(0.075f, 0.014f));

    /// <summary>The Bellringer: a cracked bell on an iron pole, its mouth to +z like the face of a hammer.</summary>
    public static MeshSketch Bellringer()
    {
        var sketch = new MeshSketch().In(Iron).At(0, 0, 0).Tube(7, new(0, -0.4f, 0, 0.026f), new(0, 0.3f, 0, 0.024f), new(0, 1.14f, 0, 0.028f));
        sketch.In(Brass).At(0, -0.41f, 0).Ball(0.045f, 0.08f, 8, 5);
        for (var wrap = 0; wrap < 3; wrap++)
        {
            sketch.In(Oxblood).At(0, -0.045f + wrap * 0.042f, 0, wrap % 2 == 0 ? 6 : -6).Lathe(7, new(0.02f, -0.019f), new(0.034f, -0.015f), new(0.034f, 0.015f), new(0.02f, 0.019f));
        }

        // Crown behind the pole, waist, and the wide lip in front.
        // Dull bronze with bright bands: a bright bell this near to the viewer would be a flash with every swing.
        sketch.In(OldBronze).At(0, 0.95f, 0, 90).Lathe(
            14, new(0, -0.24f), new(0.07f, -0.235f), new(0.125f, -0.19f), new(0.145f, -0.1f), new(0.165f, 0.04f), new(0.215f, 0.14f), new(0.26f, 0.19f), new(0.255f, 0.215f), new(0.225f, 0.21f), new(0.15f, 0.08f), new(0.12f, -0.12f), new(0, -0.15f));
        sketch.In(Brass).At(0, 0.95f, 0, 90).Lathe(14, new(0.14f, -0.085f), new(0.162f, -0.08f), new(0.165f, -0.06f), new(0.145f, -0.05f));
        sketch.In(Brass).At(0, 0.95f, 0, 90).Lathe(14, new(0.17f, 0.085f), new(0.2f, 0.09f), new(0.207f, 0.108f), new(0.18f, 0.115f));
        sketch.In(Iron).At(0, 1.15f, 0).Lathe(7, new(0.04f, -0.05f), new(0.05f, -0.04f), new(0.05f, 0.02f), new(0.02f, 0.04f));
        // The clapper hangs in its mouth, and the crack runs down from the lip.
        sketch.In(Iron).At(0, 0.95f, 0.16f).Ball(0.052f, 0.1f, 8, 6);
        return sketch.In(Ink).At(0, 0, 0).Tube(4, new(0.09f, 1.185f, 0.205f, 0.011f), new(0.068f, 1.14f, 0.12f, 0.009f), new(0.09f, 1.095f, 0.04f, 0.008f), new(0.072f, 1.08f, -0.06f, 0.004f));
    }

    /// <summary>A fist with a thumb, round the wrist joint.</summary>
    private static MeshSketch Hand(string skin, float size) => new MeshSketch().In(skin).At(0, 0, 0).Stretch(0.92f, 1, 1.05f).Ball(size, size * 2.1f, 9, 6)
        .In(skin).At(0, 0, 0).Tube(5, new(0, size * 0.3f, size * 0.7f, size * 0.36f), new(0, -size * 0.5f, size * 1.1f, size * 0.3f));
}
