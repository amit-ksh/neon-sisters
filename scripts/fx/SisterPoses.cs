using System;
using System.Numerics;
using NeonSisters.Gameplay;

namespace NeonSisters.Fx;

/// <summary>
/// All drawings of both sisters, keyed in code: which mood, and how long she has been in it. Twelve drawings a second
/// (docs/CHARACTERS.md), so between two of them nothing changes.
/// </summary>
public static class SisterPoses
{
    /// <summary>A new mood starts out of the old pose and is there after this many drawings.</summary>
    private const float BlendDrawings = 2;

    /// <param name="sister">Who.</param>
    /// <param name="mood">What she does.</param>
    /// <param name="seconds">Since when. For an attack: since the last shot or the start of the last swing.</param>
    public static SisterPose Of(SisterId sister, SisterMood mood, double seconds)
    {
        var drawing = (int)(Math.Max(0, seconds) * DrawingClock.PerSecond + 1e-6);
        return sister == SisterId.Tansy ? Tansy(mood, drawing) : Oda(mood, drawing);
    }

    /// <summary>The same, coming out of another pose.</summary>
    public static SisterPose Of(SisterId sister, SisterMood mood, double seconds, in SisterPose before)
    {
        var pose = Of(sister, mood, seconds);
        var drawing = (int)(Math.Max(0, seconds) * DrawingClock.PerSecond + 1e-6);
        // Blows and hits are there at once: they must be seen on their own frame.
        return mood is SisterMood.Attack or SisterMood.Hurt || drawing + 1 >= BlendDrawings
            ? pose
            : SisterPose.Between(before, pose, (drawing + 1) / BlendDrawings);
    }

    /// <summary>Two values in turn, each held for some drawings.</summary>
    private static float Beat(int drawing, int hold) => drawing / hold % 2 == 0 ? 1 : -1;

    /// <summary>From 0 to 1 within some drawings.</summary>
    private static float Way(int drawing, int length) => Math.Clamp(drawing / (float)length, 0, 1);

    private static SisterPose Tansy(SisterMood mood, int drawing)
    {
        var breath = Beat(drawing, 5);
        var idle = new SisterPose
        {
            Crouch = 0.02f + 0.008f * breath, Lean = 4, HeadRoll = 3 * breath, Weapon = new Vector3(-0.03f, 0.10f + 0.008f * breath, 0.33f),
            WeaponTurn = new Vector3(-8 + 2 * breath, 0, 4), Hold = 1, FreeHand = new Vector3(0.3f, 0.0f, 0.15f),
            LeftFoot = new Vector3(0.15f, 0, 0.08f), RightFoot = new Vector3(0.15f, 0, -0.06f), Face = SisterFace.Calm
        };
        switch (mood)
        {
            case SisterMood.Attack:
                // The kettle kicks. She shakes slowly: a body that jumps with every drawing is a flicker.
                var kick = drawing % 2 == 0 ? 1f : 0f;
                var sway = Beat(drawing, 4);
                return idle with
                {
                    Lean = 7 + sway, Crouch = 0.05f, Roll = 1.5f * sway, Weapon = new Vector3(-0.03f, 0.13f + 0.01f * kick, 0.35f - 0.06f * kick),
                    WeaponTurn = new Vector3(-4 - 5 * kick, 0, 4), HeadRoll = 3 * sway, LeftFoot = new Vector3(0.17f, 0, 0.1f),
                    RightFoot = new Vector3(0.17f, 0, -0.1f), Sway = -3 + 2 * sway, Face = SisterFace.Grin
                };
            case SisterMood.Guard:
                return idle with
                {
                    Crouch = 0.13f, Lean = -8 + breath, Nod = 16, Weapon = new Vector3(0, 0.36f, 0.33f), WeaponTurn = new Vector3(-62, 0, 0), Sway = 5,
                    LeftFoot = new Vector3(0.2f, 0, 0.14f), RightFoot = new Vector3(0.2f, 0, -0.12f), Face = SisterFace.Shout
                };
            case SisterMood.Hurt:
                return idle with
                {
                    Crouch = 0.08f, Lean = -20, Roll = 10, Nod = -10, HeadRoll = -14, Weapon = new Vector3(-0.12f, 0.02f, 0.28f), WeaponTurn = new Vector3(30, 18, 20), Hold = 0,
                    FreeHand = new Vector3(0.38f, 0.42f, 0.12f), LeftFoot = new Vector3(0.18f, 0, -0.16f), Sway = 14, Face = SisterFace.Hurt
                };
            case SisterMood.Special:
                // Both arms full of jars, and away with them.
                var isThrown = drawing >= 3;
                return idle with
                {
                    Crouch = isThrown ? 0.09f : 0f, Lean = isThrown ? 22 : -16, Turn = isThrown ? -24 : 20, Weapon = new Vector3(-0.2f, 0.02f, 0.22f), WeaponTurn = new Vector3(20, -20, 0), Hold = 0,
                    FreeHand = isThrown ? new Vector3(0.12f, 0.3f, 0.46f) : new Vector3(0.3f, 0.62f, -0.12f), Sway = isThrown ? -12 : 8,
                    LeftFoot = new Vector3(0.18f, 0, 0.2f), RightFoot = new Vector3(0.18f, 0, -0.16f), Face = isThrown ? SisterFace.Grin : SisterFace.Shout
                };
            case SisterMood.Cheer:
                // She cannot stand still. But her bright coat before the dark street must not hop so fast that it flashes.
                var hop = drawing % 8 is 2 or 3 ? 0.08f : drawing % 8 is 1 or 4 ? 0.03f : -0.04f;
                var lift = MathF.Max(0, hop);
                return idle with
                {
                    Crouch = -hop, Lean = -6, Roll = 6 * Beat(drawing, 8), HeadRoll = 9 * Beat(drawing, 8), Weapon = new Vector3(-0.22f, 0.5f, 0.12f), WeaponTurn = new Vector3(-75, 0, 14), Hold = 0,
                    FreeHand = new Vector3(0.3f, 0.7f, 0.06f + 0.05f * Beat(drawing, 2)), LeftFoot = new Vector3(0.18f, lift, 0.04f), RightFoot = new Vector3(0.18f, lift, 0), Sway = -10 * hop / 0.08f, Face = SisterFace.Grin
                };
            case SisterMood.Defeat:
                // She sits down, all at once, and the coat stays round her like a tent.
                var down = Way(drawing, 4);
                return idle with
                {
                    Crouch = 0.33f * down, Lean = 18 * down, Nod = 20 * down, HeadRoll = 8 * down + breath, Weapon = new Vector3(-0.08f, -0.04f, 0.3f), WeaponTurn = new Vector3(36 * down, 0, 12 * down), Hold = 1,
                    LeftFoot = new Vector3(0.2f, 0, 0.3f * down), RightFoot = new Vector3(0.2f, 0, 0.26f * down), Face = SisterFace.Hurt
                };
            case SisterMood.Run:
                return Stride(idle, drawing, 0.2f) with { Lean = 14, Roll = 7 * Beat(drawing, 3), HeadRoll = -6 * Beat(drawing, 3), Face = SisterFace.Grin };
            case SisterMood.Chosen:
                return idle with
                {
                    Lean = 13, Turn = -14, Roll = 4 * Beat(drawing, 4), Nod = -8, HeadRoll = 10 + 3 * breath, Weapon = new Vector3(-0.22f, 0.24f, 0.2f), WeaponTurn = new Vector3(-58, -10, 0), Hold = 0,
                    FreeHand = new Vector3(0.34f, 0.36f + 0.03f * breath, 0.26f), LeftFoot = new Vector3(0.18f, 0, 0.2f), RightFoot = new Vector3(0.16f, 0, -0.04f), Face = SisterFace.Grin
                };
            default:
                return idle;
        }
    }

    private static SisterPose Oda(SisterMood mood, int drawing)
    {
        var breath = Beat(drawing, 7);
        // The bell rests on her shoulder, the other hand on her hip.
        var idle = new SisterPose
        {
            Crouch = 0.006f + 0.006f * breath, Lean = 2, Turn = -8, HeadTurn = 8, Weapon = new Vector3(-0.27f, 0.10f, 0.27f), WeaponTurn = new Vector3(-38 + breath, 0, 6), Hold = 0,
            FreeHand = new Vector3(0.29f, -0.02f, 0.06f), LeftFoot = new Vector3(0.18f, 0, 0.08f), RightFoot = new Vector3(0.18f, 0, -0.08f), Face = SisterFace.Calm
        };
        switch (mood)
        {
            case SisterMood.Attack:
                return Swing(idle, drawing);
            case SisterMood.Guard:
                // The pole across, like the bar of a door.
                return idle with
                {
                    Crouch = 0.10f, Lean = 6 + breath, Turn = 0, HeadTurn = 0, Nod = 8, Weapon = new Vector3(-0.30f, 0.32f, 0.38f), WeaponTurn = new Vector3(0, 0, -78), Hold = 1,
                    LeftFoot = new Vector3(0.22f, 0, 0.18f), RightFoot = new Vector3(0.22f, 0, -0.1f), Sway = 2, Face = SisterFace.Shout
                };
            case SisterMood.Hurt:
                return idle with
                {
                    Crouch = 0.07f, Lean = -13, Roll = -9, Turn = 14, Nod = 14, HeadRoll = 10, WeaponTurn = new Vector3(-20, 0, 26), Hold = 0, FreeHand = new Vector3(0.12f, 0.24f, 0.26f),
                    LeftFoot = new Vector3(0.2f, 0, -0.1f), Sway = 6, Face = SisterFace.Hurt
                };
            case SisterMood.Special:
                // Up on her toes with all of it, then down on the cobbles.
                return drawing < 3
                    ? idle with
                    {
                        Crouch = -0.04f, Lean = -14, Turn = 0, HeadTurn = 0, Nod = -14, Weapon = new Vector3(-0.05f, 0.56f, 0.12f), WeaponTurn = new Vector3(-28, 0, 0), Hold = 1, Sway = 8, Face = SisterFace.Shout
                    }
                    : idle with
                    {
                        Crouch = 0.24f, Lean = 30, Turn = 0, HeadTurn = 0, Nod = -12, Weapon = new Vector3(-0.05f, 0.12f, 0.48f), WeaponTurn = new Vector3(80, 0, 0), Hold = 1,
                        LeftFoot = new Vector3(0.24f, 0, 0.32f), RightFoot = new Vector3(0.22f, 0, -0.18f), Sway = -10, Face = SisterFace.Shout
                    };
            case SisterMood.Cheer:
                // One lift of the bell. For her that is dancing.
                var up = Beat(drawing, 6);
                return idle with
                {
                    Lean = -4, Turn = 0, HeadTurn = 0, Nod = -6, Weapon = new Vector3(-0.32f, 0.56f + 0.05f * up, 0.10f), WeaponTurn = new Vector3(-6, 0, 8 + 4 * up), Hold = 0,
                    FreeHand = new Vector3(0.30f, 0.0f, 0.05f), Face = SisterFace.Grin
                };
            case SisterMood.Defeat:
                // Down on one knee, holding on to the pole.
                var down = Way(drawing, 5);
                return idle with
                {
                    Crouch = 0.44f * down, Lean = 20 * down, Turn = 0, HeadTurn = 0, Nod = 26 * down, Weapon = new Vector3(-0.30f, 0.12f + 0.12f * down, 0.34f), WeaponTurn = new Vector3(float.Lerp(-38, -18, down), 0, 4), Hold = 0,
                    FreeHand = new Vector3(0.24f, -0.05f, 0.3f), LeftFoot = new Vector3(0.2f, 0, 0.34f * down), RightFoot = new Vector3(0.18f, 0, -0.36f * down), Face = SisterFace.Hurt
                };
            case SisterMood.Run:
                return Stride(idle, drawing, 0.26f) with { Lean = 15, Turn = 5 * Beat(drawing, 3), HeadTurn = -5 * Beat(drawing, 3), Face = SisterFace.Calm };
            case SisterMood.Chosen:
                return idle with
                {
                    Lean = 10, Turn = 14, HeadTurn = -10, Nod = -4, HeadRoll = -5, FreeHand = new Vector3(0.33f, 0.02f, 0.1f), LeftFoot = new Vector3(0.2f, 0, 0.24f), RightFoot = new Vector3(0.18f, 0, -0.08f), Face = SisterFace.Grin
                };
            default:
                return idle;
        }
    }

    /// <summary>One stroke: it lands a tenth of a second after its start, rings out, and goes up again for the next.</summary>
    private static SisterPose Swing(in SisterPose idle, int drawing)
    {
        var ready = idle with
        {
            Crouch = 0.05f, Lean = -8, Turn = -16, HeadTurn = 14, Weapon = new Vector3(-0.12f, 0.42f, 0.16f), WeaponTurn = new Vector3(-52, 0, 8), Hold = 1,
            LeftFoot = new Vector3(0.22f, 0, 0.18f), RightFoot = new Vector3(0.22f, 0, -0.1f), Sway = 6, Face = SisterFace.Calm
        };
        var struck = ready with
        {
            Crouch = 0.13f, Lean = 24, Turn = 14, HeadTurn = -10, Nod = -14, Weapon = new Vector3(-0.05f, 0.24f, 0.48f), WeaponTurn = new Vector3(74, 0, 0), Sway = -12, Face = SisterFace.Shout
        };
        return drawing switch
        {
            0 => SisterPose.Between(ready, struck, 0.45f),
            1 or 2 => struck,
            3 => struck with { WeaponTurn = new Vector3(64, 0, 0), Lean = 20 },
            < 7 => SisterPose.Between(struck, ready, (drawing - 3) / 4f) with { Face = SisterFace.Calm },
            _ => ready
        };
    }

    /// <summary>Running on the spot: the road moves, not she.</summary>
    private static SisterPose Stride(in SisterPose idle, int drawing, float length)
    {
        var (sine, cosine) = MathF.SinCos(MathF.Tau * (drawing % 6) / 6);
        return idle with
        {
            Crouch = 0.04f + 0.03f * MathF.Abs(sine), LeftFoot = new Vector3(idle.LeftFoot.X * 0.6f, MathF.Max(0, cosine) * 0.16f, sine * length),
            RightFoot = new Vector3(idle.RightFoot.X * 0.6f, MathF.Max(0, -cosine) * 0.16f, -sine * length), Sway = 10 * cosine
        };
    }
}
